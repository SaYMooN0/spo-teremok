import type { Handle } from '@sveltejs/kit/hooks';

export const handle: Handle = async ({ event, resolve }) => {
	// TODO: HttpOnly access/refresh cookies -> Auth/BFF; concurrency-safe refresh.
	// No production auth bypass and no module-level per-user state.
	event.locals.user = null;
	return resolve(event);
};
