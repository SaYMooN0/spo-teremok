import { pageData, pageOffset } from '#lib/server/page-data.ts';
import type { Content, Page, PublicWork, Render } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const page = Math.floor(pageOffset(event.url) / 20) + 1;
	const offset = (page - 1) * 20;
	const path = '/api/v1/works/' + encodeURIComponent(event.params.workId);
	const [work, content, renders] = await Promise.all([
		pageData<PublicWork>(event, path),
		pageData<Content>(event, path + '/content'),
		pageData<Page<Render>>(event, path + '/renders?page=' + page)
	]);
	return { work, content, renders, offset, workId: event.params.workId };
};
