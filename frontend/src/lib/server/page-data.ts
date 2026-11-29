import type { RequestEvent } from '@sveltejs/kit';
import { api } from '#lib/server/api.ts';
import { apiRequest } from '#lib/ts/backend-communication/api-client.ts';

export function pageData<T>(event: RequestEvent, path: string) {
	return apiRequest<T>((_input, init) => api(event, path, init), path);
}

export function pageOffset(url: URL) {
	const value = Number(url.searchParams.get('offset'));
	return Number.isSafeInteger(value) && value >= 0 && value <= 2147483647 ? value : 0;
}
