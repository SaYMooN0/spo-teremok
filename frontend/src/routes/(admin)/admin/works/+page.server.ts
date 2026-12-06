import { workList } from '#lib/server/work-list.ts';
import type { AdminSummary } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const result = workList<AdminSummary>(event, true);
	return { ...result, list: await result.list };
};
