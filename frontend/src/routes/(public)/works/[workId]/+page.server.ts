import type { PageServerLoad } from './$types';
export const load: PageServerLoad = async ({ params, fetch }) => {
	// TODO: typed service load with fetch; never store user data in module-level state.
	void fetch;
	return { workId: 'workId' in params ? params.workId : null };
};
