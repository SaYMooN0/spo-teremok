import { error } from '@sveltejs/kit';
import { pageData } from '#lib/server/page-data.ts';
import type { Content, Page, Take } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const { workId, roleId } = event.params;
	const user = event.locals.user;
	// The layout's redirect also runs when the page's data loads in parallel.
	if (!user || !user.emailConfirmed || user.mustChangePassword) {
		return { workId, roleId, content: null, takes: null };
	}
	const [content, takes] = await Promise.all([
		pageData<Content>(event, '/api/v1/works/' + encodeURIComponent(workId) + '/content'),
		pageData<Page<Take>>(event, '/api/v1/roles/' + encodeURIComponent(roleId) + '/takes')
	]);
	if (content.isSuccess && !content.data.roles.some((role) => role.id === roleId.toLowerCase())) {
		error(404, 'Роль не найдена.');
	}
	return { workId, roleId, content, takes };
};
