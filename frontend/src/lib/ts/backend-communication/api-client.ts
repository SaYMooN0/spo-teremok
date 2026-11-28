import type { ApiResult, Err } from '../errors/err';

export async function apiRequest<T>(
	fetcher: typeof fetch,
	url: string,
	init?: RequestInit
): Promise<ApiResult<T>> {
	try {
		const response = await fetcher(url, init);
		if (!response.ok) {
			const body: unknown = await response.json().catch(() => null);
			const errs =
				body && typeof body === 'object' && 'errs' in body && Array.isArray(body.errs)
					? body.errs.filter(
							(err): err is Err =>
								!!err && typeof err === 'object' && typeof err.code === 'string'
						)
					: [];
			return { isSuccess: false, errs: errs.length ? errs : [{ code: 'server.unexpected' }] };
		}
		return {
			isSuccess: true,
			data: response.status === 204 ? (undefined as T) : ((await response.json()) as T)
		};
	} catch {
		return { isSuccess: false, errs: [{ code: 'network.unavailable' }] };
	}
}
