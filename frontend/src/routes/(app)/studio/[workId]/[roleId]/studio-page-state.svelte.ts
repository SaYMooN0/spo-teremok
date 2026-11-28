import { apiRequest } from '#lib/ts/backend-communication/api-client.ts';
import type { Err } from '#lib/ts/errors/err.ts';

export type Take = { id: string; name: string; createdAt: string; durationMs: number };
type Mode = 'idle' | 'recording' | 'saving';

export class StudioPageState {
	mode = $state<Mode>('idle');
	takes = $state<Take[]>([]);
	selectedTakeId = $state<string | null>(null);
	sort = $state<'date' | 'duration' | 'name'>('date');
	direction = $state<'asc' | 'desc'>('desc');
	errs = $state<Err[]>([]);
	busyTakeId = $state<string | null>(null);
	sortedTakes = $derived.by(() =>
		[...this.takes].sort((a, b) => {
			const diff =
				this.sort === 'name'
					? a.name.localeCompare(b.name, 'ru')
					: this.sort === 'duration'
						? a.durationMs - b.durationMs
						: Date.parse(a.createdAt) - Date.parse(b.createdAt);
			return (diff || a.id.localeCompare(b.id)) * (this.direction === 'asc' ? 1 : -1);
		})
	);

	constructor(readonly roleId: string) {}
	toggleDirection() {
		this.direction = this.direction === 'asc' ? 'desc' : 'asc';
	}
	async renameTake(id: string, rawName: string) {
		const name = rawName.trim();
		if (!name || name.length > 80) {
			this.errs = [{ code: 'validation.length', field: 'name', args: { min: 1, max: 80 } }];
			return false;
		}
		this.busyTakeId = id;
		try {
			const result = await apiRequest<Take>(fetch, '/api/v1/takes/' + id, {
				method: 'PATCH',
				headers: { 'Content-Type': 'application/json' },
				body: JSON.stringify({ name })
			});
			if (!result.isSuccess) {
				this.errs = result.errs;
				return false;
			}
			this.takes = this.takes.map((take) =>
				take.id === id ? { ...take, name: result.data.name } : take
			);
			this.errs = [];
			return true;
		} finally {
			this.busyTakeId = null;
		}
	}
	// TODO: recording/upload/publication state transitions; release media/timers/object URLs.
}
