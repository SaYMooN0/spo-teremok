import { pageData } from '#lib/server/page-data.ts';
import type { Statistics } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => ({
	statistics: await pageData<Statistics>(event, '/api/v1/admin/statistics')
});
