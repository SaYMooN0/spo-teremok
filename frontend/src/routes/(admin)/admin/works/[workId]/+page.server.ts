import { error } from '@sveltejs/kit';
import { pageData } from '#lib/server/page-data.ts';
import type { AdminWork } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const work = await pageData<AdminWork>(event, '/api/v1/admin/works/' + event.params.workId);
	if (
		!work.isSuccess &&
		work.errs.some(({ code }) => code === 'work.not_found' || code === 'request.not_found')
	) {
		error(404, 'Произведение не найдено');
	}
	return { work };
};
