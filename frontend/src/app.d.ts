import type { User } from '#lib/server/api.ts';

declare global {
	namespace App {
		interface Locals {
			user: User | null;
			accessToken?: string;
			requestId: string;
		}
	}
}
export {};
