import type { ApiResult, Err } from '../errors/err';

const statusCodes: Record<number, string> = {
	400: 'request.invalid',
	401: 'auth.required',
	403: 'auth.forbidden',
	404: 'request.not_found',
	409: 'request.conflict',
	413: 'request.too_large',
	415: 'request.content_type',
	429: 'request.rate_limited',
	503: 'network.unavailable'
};

export async function apiRequest<T>(
	fetcher: typeof fetch,
	url: string,
	init?: RequestInit
): Promise<ApiResult<T>> {
	try {
		const response = await fetcher(url, init);
		if (!response.ok) {
			const body: unknown = await response.json().catch(() => null);
			const errs =
				body && typeof body === 'object' && 'errs' in body && Array.isArray(body.errs)
					? body.errs.filter(
							(err): err is Err =>
								!!err && typeof err === 'object' && typeof err.code === 'string'
						)
					: [];
			return {
				isSuccess: false,
				errs: errs.length
					? errs
					: [{ code: statusCodes[response.status] ?? 'server.unexpected' }]
			};
		}
		const isJson = response.headers.get('content-type')?.includes('json');
		return {
			isSuccess: true,
			data: isJson ? ((await response.json()) as T) : (undefined as T)
		};
	} catch {
		return { isSuccess: false, errs: [{ code: 'network.unavailable' }] };
	}
}

export function jsonRequest(method: string, body?: unknown, key?: string): RequestInit {
	const headers = new Headers();
	if (body !== undefined) headers.set('content-type', 'application/json');
	if (key) headers.set('idempotency-key', key);
	return { method, headers, body: body === undefined ? undefined : JSON.stringify(body) };
}

export function submissionKey(previous: { body: string; key: string } | undefined, input: unknown) {
	const body = JSON.stringify(input);
	return previous?.body === body ? previous : { body, key: crypto.randomUUID() };
}
