import type { PageServerLoad } from './$types';
export const load: PageServerLoad = ({ params }) => ({
	workId: params.workId,
	roleId: params.roleId
});
