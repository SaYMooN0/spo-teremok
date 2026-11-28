declare global {
	namespace App {
		interface Locals {
			user: { id: string; displayName: string; isAdmin: boolean } | null;
		}
	}
}
export {};
