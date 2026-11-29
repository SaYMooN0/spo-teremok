import { randomUUID } from 'node:crypto';
import { json, type RequestEvent } from '@sveltejs/kit';

export type User = {
	id: string;
	displayName: string;
	email: string;
	role: 'User' | 'Admin';
	isAdmin: boolean;
	emailConfirmed: boolean;
	mustChangePassword: boolean;
};

type Session = {
	accessToken: string;
	refreshToken: string;
	user: User;
};
type Service = 'AUTH' | 'CATALOG' | 'CONTENT' | 'DRAFTS' | 'RECORDINGS';

const accessCookie = 'teremok_access';
const refreshCookie = 'teremok_refresh';
const clientHeaders = ['accept', 'content-type', 'idempotency-key', 'range'];
const responseHeaders = [
	'content-type',
	'content-length',
	'content-range',
	'content-disposition',
	'accept-ranges',
	'retry-after',
	'location',
	'x-request-id'
];
const guid = '[\\da-fA-F]{8}(?:-[\\da-fA-F]{4}){3}-[\\da-fA-F]{12}';
const routes: [Service, string, string][] = [
	['AUTH', 'GET', 'auth/me'],
	[
		'AUTH',
		'POST',
		'auth/(register|login|logout|confirm-email|resend-confirmation|forgot-password|reset-password|change-password)'
	],
	['AUTH', 'PATCH', 'auth/profile'],
	['CATALOG', 'GET', `works(?:/${guid})?`],
	['CATALOG', 'GET', `admin/(?:statistics|works(?:/${guid})?)`],
	['CATALOG', 'POST', `admin/works(?:/import|/${guid}/publish)?`],
	['CATALOG', 'PUT', `admin/works/${guid}`],
	['CATALOG', 'DELETE', `admin/works/${guid}`],
	['CONTENT', 'GET', `works/${guid}/content`],
	['DRAFTS', 'GET', `roles/${guid}/takes|takes/${guid}/audio|publication-operations/${guid}`],
	['DRAFTS', 'POST', `fragments/${guid}/takes|roles/${guid}/publications`],
	['DRAFTS', 'PATCH', `takes/${guid}`],
	['DRAFTS', 'DELETE', `takes/${guid}`],
	[
		'RECORDINGS',
		'GET',
		`works/${guid}/(?:renders|role-publications)|me/renders|renders/${guid}(?:/outputs/\\d+)?`
	],
	['RECORDINGS', 'POST', 'renders']
];
const rules = routes.map(([service, method, pattern]) => ({
	service,
	method,
	pattern: new RegExp(`^/api/v1/(?:${pattern})$`)
}));

const pendingRefreshes = new Map<string, Promise<Session | null | undefined>>();

function backend(service: Service) {
	const base = process.env[`${service}_API_URL`];
	if (!base) throw new Error(`Configure ${service}_API_URL`);
	const url = new URL(base);
	if (!['http:', 'https:'].includes(url.protocol) || url.username || url.password)
		throw new Error(`Invalid ${service}_API_URL`);
	return url;
}

function configuredOrigin() {
	const value = process.env.PUBLIC_ORIGIN;
	if (!value) return undefined;
	const url = new URL(value);
	if (
		url.username ||
		url.password ||
		url.pathname !== '/' ||
		url.search ||
		url.hash ||
		(url.protocol !== 'https:' &&
			!(
				url.protocol === 'http:' &&
				['localhost', '127.0.0.1', '[::1]'].includes(url.hostname)
			))
	) {
		throw new Error('PUBLIC_ORIGIN needs HTTPS or HTTP on a loopback address');
	}
	return url.origin;
}

export function checkProxyConfiguration() {
	for (const service of new Set(rules.map((rule) => rule.service))) backend(service);
	if (!configuredOrigin()) throw new Error('Configure PUBLIC_ORIGIN');
}

function expectedOrigin(event: RequestEvent) {
	return configuredOrigin() ?? event.url.origin;
}

function cookiesOptions(event: RequestEvent) {
	return {
		path: '/',
		httpOnly: true,
		secure: expectedOrigin(event).startsWith('https:'),
		sameSite: 'lax' as const
	};
}

function userOf(user: User) {
	return { ...user, isAdmin: user.role === 'Admin' };
}

function saveSession(event: RequestEvent, session: Session) {
	const options = cookiesOptions(event);
	event.cookies.set(accessCookie, session.accessToken, { ...options, maxAge: 15 * 60 });
	event.cookies.set(refreshCookie, session.refreshToken, {
		...options,
		maxAge: 30 * 24 * 60 * 60
	});
	event.locals.accessToken = session.accessToken;
	event.locals.user = userOf(session.user);
}

function clearSession(event: RequestEvent) {
	const options = cookiesOptions(event);
	event.cookies.delete(accessCookie, options);
	event.cookies.delete(refreshCookie, options);
	event.locals.user = null;
	delete event.locals.accessToken;
}

function failure(event: RequestEvent, code: string, status: number) {
	return json(
		{ errs: [{ code }], requestId: event.locals.requestId },
		{ status, headers: { 'x-request-id': event.locals.requestId, 'cache-control': 'no-store' } }
	);
}

async function upstream(
	event: RequestEvent,
	service: Service,
	path: string,
	init: RequestInit = {}
) {
	const headers = new Headers(init.headers);
	headers.set('x-request-id', event.locals.requestId);
	headers.set('accept-encoding', 'identity');
	if (event.locals.accessToken)
		headers.set('authorization', `Bearer ${event.locals.accessToken}`);
	const options = { ...init, headers, redirect: 'manual', duplex: 'half' } as RequestInit;
	try {
		const target = new URL(path, backend(service));
		const result = await fetch(target, options);
		if (result.status >= 300 && result.status < 400 && result.status !== 304) {
			await result.body?.cancel();
			return failure(event, 'network.unavailable', 502);
		}
		return result;
	} catch {
		return failure(event, 'network.unavailable', 503);
	}
}

export function api(event: RequestEvent, path: string, init: RequestInit = {}) {
	const method = (init.method ?? 'GET').toUpperCase();
	const service = rules.find(
		(rule) => rule.method === method && rule.pattern.test(path.split('?')[0] ?? '')
	)?.service;
	if (!service) return Promise.resolve(failure(event, 'request.not_found', 404));
	return upstream(event, service, path, init);
}

export function initializeRequest(event: RequestEvent) {
	event.locals.user = null;
	event.locals.requestId = randomUUID();
}

async function refreshSession(event: RequestEvent, refreshToken: string) {
	let pending = pendingRefreshes.get(refreshToken);
	if (!pending) {
		pending = upstream(event, 'AUTH', '/api/v1/auth/refresh', {
			method: 'POST',
			headers: { 'content-type': 'application/json' },
			body: JSON.stringify({ refreshToken }),
			signal: AbortSignal.timeout(10000)
		})
			.then(async (response) => {
				if (response.ok) return (await response.json()) as Session;
				await response.body?.cancel();
				if (response.status === 401 || response.status === 403) return null;
			})
			.catch(() => undefined);
		pendingRefreshes.set(refreshToken, pending);
		const current = pending;
		void current.finally(() => {
			if (pendingRefreshes.get(refreshToken) === current)
				pendingRefreshes.delete(refreshToken);
		});
	}
	const session = await pending;
	if (session) saveSession(event, session);
	else if (session === null) clearSession(event);
}

export async function restoreSession(event: RequestEvent) {
	const accessToken = event.cookies.get(accessCookie);
	if (accessToken) {
		event.locals.accessToken = accessToken;
		const me = await api(event, '/api/v1/auth/me', { signal: AbortSignal.timeout(10000) });
		if (me.ok) {
			event.locals.user = userOf((await me.json()) as User);
			return;
		}
		await me.body?.cancel();
		delete event.locals.accessToken;
		if (me.status !== 401 && me.status !== 403) return;
	}
	const refreshToken = event.cookies.get(refreshCookie);
	if (refreshToken) await refreshSession(event, refreshToken);
	else if (accessToken) clearSession(event);
}

export function isTrustedOrigin(event: RequestEvent) {
	const { method, headers } = event.request;
	return (
		['GET', 'HEAD', 'OPTIONS'].includes(method) ||
		headers.get('origin') === expectedOrigin(event)
	);
}

export async function proxy(event: RequestEvent) {
	const { request, url } = event;
	const path = url.pathname;
	if (!isTrustedOrigin(event)) return failure(event, 'auth.forbidden', 403);
	if (path === '/api/v1/auth/me') {
		if (!event.locals.user) return failure(event, 'auth.required', 401);
		return json(event.locals.user, { headers: { 'cache-control': 'no-store' } });
	}
	const headers = new Headers();
	for (const key of clientHeaders) {
		const value = request.headers.get(key);
		if (value) headers.set(key, value);
	}
	let body: BodyInit | null = request.body;
	const logout = path === '/api/v1/auth/logout';
	if (logout) {
		headers.set('content-type', 'application/json');
		body = JSON.stringify({ refreshToken: event.cookies.get(refreshCookie) ?? '' });
	}
	const response = await api(event, path + url.search, {
		method: request.method,
		headers,
		body,
		signal: request.signal
	});
	if (response.ok && (path === '/api/v1/auth/login' || path === '/api/v1/auth/change-password')) {
		if (response.status === 204) {
			clearSession(event);
			return new Response(null, {
				status: 204,
				headers: { 'cache-control': 'no-store' }
			});
		}
		const session = (await response.json()) as Session;
		saveSession(event, session);
		return json(event.locals.user, { headers: { 'cache-control': 'no-store' } });
	}
	if (logout && (response.ok || response.status === 401)) clearSession(event);
	const outgoing = new Headers({ 'cache-control': 'no-store' });
	for (const key of responseHeaders) {
		const value = response.headers.get(key);
		if (value) outgoing.set(key, value);
	}
	return new Response(response.body, { status: response.status, headers: outgoing });
}
