export function recordingRange(text: string | number) {
	const words =
		typeof text === 'number'
			? text
			: (text.match(/[\p{L}\p{N}]+(?:[-'’][\p{L}\p{N}]+)*/gu)?.length ?? 0);
	return {
		minSeconds: Math.max(0.1, words / 25),
		maxSeconds: Math.min(240, Math.max(8, words * 1.5 + 5))
	};
}
export const audioFormats = ['mp3', 'wav', 'ogg'] as const;
export type AudioFormat = (typeof audioFormats)[number];
