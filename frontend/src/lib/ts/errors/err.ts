export type Err = {
	code: string;
	field?: string | null;
	args?: Record<string, unknown> | null;
};
export type ApiResult<T> = { isSuccess: true; data: T } | { isSuccess: false; errs: Err[] };
