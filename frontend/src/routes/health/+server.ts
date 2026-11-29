import { checkProxyConfiguration } from '#lib/server/api.ts';

export const GET = () => {
	try {
		checkProxyConfiguration();
		return new Response('ok');
	} catch (error) {
		console.error(error);
		return new Response('Configuration unavailable', { status: 503 });
	}
};
