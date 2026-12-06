import { pageData } from '#lib/server/page-data.ts';
import type { Content, Page, PublicWork, RolePublication } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const workId = event.params.workId;
	const path = '/api/v1/works/' + encodeURIComponent(workId);
	const [work, content] = await Promise.all([
		pageData<PublicWork>(event, path),
		pageData<Content>(event, path + '/content')
	]);
	const publications = Object.fromEntries(
		await Promise.all(
			(content.isSuccess ? content.data.roles : []).map(
				async (role) =>
					[
						role.id,
						await pageData<Page<RolePublication>>(
							event,
							path + '/role-publications?roleId=' + role.id
						)
					] as const
			)
		)
	);
	return { workId, work, content, publications };
};
