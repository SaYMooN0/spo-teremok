import { checkProxyConfiguration } from '#lib/server/api.ts';

let unavailable = false;

export const GET = () => {
	try {
		checkProxyConfiguration();
		if (unavailable) {
			unavailable = false;
			console.log(
				JSON.stringify({
					LogKind: 'infrastructure',
					LogLevel: 'Information',
					Message: 'Frontend configuration recovered'
				})
			);
		}
		return new Response('ok');
	} catch {
		if (!unavailable) {
			unavailable = true;
			console.error(
				JSON.stringify({
					LogKind: 'infrastructure',
					LogLevel: 'Error',
					Message: 'Frontend configuration unavailable'
				})
			);
		}
		return new Response('Configuration unavailable', { status: 503 });
	}
};
