import { workList } from '#lib/server/work-list.ts';
import type { PublicWork } from '#lib/ts/work/contracts.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async (event) => {
	const { list, ...query } = workList<PublicWork>(event);
	return { ...query, list: await list };
};
