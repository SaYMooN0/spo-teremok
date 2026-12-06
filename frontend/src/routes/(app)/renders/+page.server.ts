import { pageData, pageOffset } from '#lib/server/page-data.ts';
import type { Page, PublicWork, Render } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const offset = pageOffset(event.url);
	const list = await pageData<Page<Render>>(
		event,
		'/api/v1/me/renders?page=' + (Math.floor(offset / 20) + 1)
	);
	const ids = new Set(list.isSuccess ? list.data.items.map((render) => render.workId) : []);
	const titles = Object.fromEntries(
		await Promise.all(
			[...ids].map(async (id) => {
				const work = await pageData<PublicWork>(event, '/api/v1/works/' + id);
				return [id, work.isSuccess ? work.data.title : 'Озвучка'] as const;
			})
		)
	);
	return { list, offset, titles };
};
