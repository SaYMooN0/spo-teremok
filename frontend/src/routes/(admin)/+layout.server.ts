import { error, redirect } from '@sveltejs/kit';
import type { LayoutServerLoad } from './$types';

export const load: LayoutServerLoad = ({ locals }) => {
	const user = locals.user;
	if (!user) redirect(303, '/login');
	if (user.mustChangePassword || !user.emailConfirmed) redirect(303, '/account');
	if (!user.isAdmin) error(403, 'Нет доступа.');
	return { user };
};
