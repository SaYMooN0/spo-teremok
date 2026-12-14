import { error } from '@sveltejs/kit';
import { pageData } from '#lib/server/page-data.ts';
import type { Content, TakePage } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const { workId, roleId } = event.params;
	const user = event.locals.user;
	// The layout's redirect also runs when the page's data loads in parallel.
	if (!user || !user.emailConfirmed || user.mustChangePassword) {
		return { workId, roleId, content: null, takes: null };
	}
	const content = await pageData<Content>(
		event,
		'/api/v1/works/' + encodeURIComponent(workId) + '/content'
	);
	if (!content.isSuccess) return { workId, roleId, content, takes: null };
	const role = content.data.roles.find((item) => item.id === roleId.toLowerCase());
	if (!role) {
		error(404, 'Роль не найдена.');
	}
	const first = content.data.segments
		.flatMap((segment) => segment.fragments)
		.find((line) => line.roleId === role.id);
	const takes = first
		? await pageData<TakePage>(
				event,
				'/api/v1/roles/' + role.id + '/takes?fragmentId=' + first.id
			)
		: {
				isSuccess: true as const,
				data: { items: [], total: 0, nextNumber: 1, recordedFragments: [], selections: [] }
			};
	return { workId, roleId, content, takes };
};
