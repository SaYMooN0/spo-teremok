import {
	apiRequest,
	jsonRequest,
	submissionKey
} from '#lib/ts/backend-communication/api-client.ts';
import type { ApiResult, Err } from '#lib/ts/errors/err.ts';
import type { AudioFormat } from '#lib/ts/media/recording-duration.ts';
import type { AcceptedOperation, Page, Render, RolePublication } from '#lib/ts/work/contracts.ts';

export class AssemblePageState {
	format = $state<AudioFormat>('mp3');
	split = $state(false);
	selection = $state<Record<string, string>>({});
	options = $state<Record<string, ApiResult<Page<RolePublication>>>>({});
	optionErrors = $state<Record<string, Err[]>>({});
	loadingRole = $state<Record<string, boolean>>({});
	errors = $state<Err[]>([]);
	statusErrors = $state<Err[]>([]);
	job = $state<Render>();
	tracking = $state<AcceptedOperation>();
	waiting = $derived(
		!!this.tracking && (!this.job || ['Queued', 'Running'].includes(this.job.status))
	);
	busy = $state(false);
	private submitted: { body: string; key: string } | undefined;
	private lifetime = new AbortController();

	constructor(
		private workId: string,
		private roles: string[],
		publications: Record<string, ApiResult<Page<RolePublication>>>
	) {
		this.options = { ...publications };
	}

	ready = $derived.by(
		() => this.roles.length > 0 && this.roles.every((id) => !!this.selection[id])
	);

	async loadOptions(roleId: string) {
		if (this.loadingRole[roleId]) return;
		this.loadingRole[roleId] = true;
		this.optionErrors[roleId] = [];
		try {
			const previous = this.options[roleId];
			const items = previous?.isSuccess ? previous.data.items : [];
			const path = '/api/v1/works/' + this.workId + '/role-publications';
			const query =
				'?roleId=' +
				encodeURIComponent(roleId) +
				'&page=' +
				(Math.floor(items.length / 20) + 1);
			const result = await apiRequest<Page<RolePublication>>(fetch, path + query, {
				signal: this.lifetime.signal
			});
			if (this.lifetime.signal.aborted) return;
			if (result.isSuccess) {
				const additional = result.data.items.filter(
					(item) => !items.some((previous) => previous.id === item.id)
				);
				this.options[roleId] = {
					isSuccess: true,
					data: { items: [...items, ...additional], total: result.data.total }
				};
			} else {
				this.optionErrors[roleId] = result.errs;
			}
		} finally {
			this.loadingRole[roleId] = false;
		}
	}

	async create() {
		if (!this.ready || this.waiting || this.busy) return;
		this.busy = true;
		this.errors = [];
		this.statusErrors = [];
		const body = {
			workId: this.workId,
			format: this.format,
			splitBySegment: this.split,
			publicationIds: this.roles.map((role) => this.selection[role])
		};
		try {
			this.submitted = submissionKey(this.submitted, body);
			const result = await apiRequest<AcceptedOperation>(fetch, '/api/v1/renders', {
				...jsonRequest('POST', body, this.submitted.key),
				signal: this.lifetime.signal
			});
			if (this.lifetime.signal.aborted) return;
			if (!result.isSuccess) {
				this.errors = result.errs;
				return;
			}
			this.job = undefined;
			this.tracking = result.data;
			this.submitted = undefined;
		} finally {
			this.busy = false;
		}
	}

	async update(signal: AbortSignal) {
		const current = this.tracking;
		if (!current || !this.waiting) return;
		const result = await apiRequest<Render>(fetch, current.statusUrl, { signal });
		if (signal.aborted || current !== this.tracking) return;
		if (result.isSuccess) {
			this.statusErrors = [];
			this.job = result.data;
		} else this.statusErrors = result.errs;
	}

	dispose() {
		this.lifetime.abort();
	}
}
