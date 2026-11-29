import type { Handle } from '@sveltejs/kit/hooks';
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
