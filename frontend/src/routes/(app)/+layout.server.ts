import { redirect } from '@sveltejs/kit';
import type { LayoutServerLoad } from './$types';

export const load: LayoutServerLoad = ({ locals, url }) => {
	const user = locals.user;
	if (!user) redirect(303, '/login?returnTo=' + encodeURIComponent(url.pathname + url.search));
	if (url.pathname !== '/account' && (user.mustChangePassword || !user.emailConfirmed)) {
		redirect(303, '/account');
	}
	return { user };
};
