import type { RequestEvent } from '@sveltejs/kit';
import { pageData, pageOffset } from './page-data';
import type { Page } from '#lib/ts/work/contracts.ts';

export function workList<T>(event: RequestEvent, admin = false) {
	const { url } = event;
	const sorts = admin ? ['updatedAt', 'title', 'author'] : ['publishedAt', 'title', 'author'];
	const requestedSort = url.searchParams.get('sort') ?? '';
	const sort = sorts.includes(requestedSort) ? requestedSort : sorts[0];
	const requestedDirection = url.searchParams.get('direction');
	const direction =
		requestedDirection === 'asc' || requestedDirection === 'desc'
			? requestedDirection
			: sort === 'title' || sort === 'author'
				? 'asc'
				: 'desc';
	const search = (url.searchParams.get('search') ?? '').trim().slice(0, 200);
	const offset = pageOffset(url);
	const query = new URLSearchParams({ sort, direction, search, offset: String(offset) });
	const list = pageData<Page<T>>(
		event,
		(admin ? '/api/v1/admin/works' : '/api/v1/works') + '?' + query
	);
	return { list, offset, search, sort, direction };
}
