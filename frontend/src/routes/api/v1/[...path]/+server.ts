import { json } from '@sveltejs/kit';
import type { RequestHandler } from './$types';

// TODO: allowlisted BFF routing, HttpOnly cookies, Origin/CSRF, refresh, streaming audio.
// Never expose service credentials, arbitrary upstream URLs or raw token JSON to the browser.
const notImplemented: RequestHandler = () =>
	json({ errs: [{ code: 'scaffold.not_implemented' }] }, { status: 501 });
export const GET = notImplemented;
export const POST = notImplemented;
export const PUT = notImplemented;
export const PATCH = notImplemented;
export const DELETE = notImplemented;
