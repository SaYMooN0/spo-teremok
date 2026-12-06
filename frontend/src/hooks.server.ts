import type { Handle, HandleServerError } from '@sveltejs/kit/hooks';
import { initializeRequest, isTrustedOrigin, restoreSession } from '#lib/server/api.ts';

export const handle: Handle = async ({ event, resolve }) => {
	initializeRequest(event);
	if (isTrustedOrigin(event)) {
		const authAction =
			event.url.pathname.startsWith('/api/v1/auth/') && event.request.method === 'POST';
		const needsSession = ['logout', 'change-password'].some(
			(action) => event.url.pathname === '/api/v1/auth/' + action
		);
		if (!authAction || needsSession) await restoreSession(event);
	}
	return resolve(event);
};

export const handleError: HandleServerError = (failure) => {
	const { event } = failure;
	const status = failure.kind === 'unknown' ? 500 : (failure.error.status ?? 500);
	if (status < 500) return;

	console.error(
		JSON.stringify({
			LogKind: 'error',
			LogLevel: 'Error',
			Message: 'Frontend request failed',
			RequestId: event.locals.requestId,
			Route: event.route.id,
			Status: status
		})
	);
};
