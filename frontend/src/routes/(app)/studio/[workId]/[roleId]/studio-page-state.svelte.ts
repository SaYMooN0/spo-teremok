import { SvelteSet, SvelteURLSearchParams } from 'svelte/reactivity';
import {
	apiRequest,
	jsonRequest,
	submissionKey
} from '#lib/ts/backend-communication/api-client.ts';
import type { ApiResult, Err } from '#lib/ts/errors/err.ts';
import { recordingRange, type AudioFormat } from '#lib/ts/media/recording-duration.ts';
import type {
	AcceptedOperation,
	Content,
	Page,
	PublicationOperation,
	Take
} from '#lib/ts/work/contracts.ts';

type Sort = 'date' | 'duration' | 'name';
type MediaMode = 'idle' | 'requesting' | 'recording' | 'stopping' | 'saving';
const limit = 20;
const fileLimit = 100 * 1024 * 1024;

export class StudioPageState {
	readonly roleName: string;
	readonly lines;
	private readonly request = new AbortController();
	private readonly storageKey: string;
	private readonly selectionKey: string;
	private stream: MediaStream | undefined;
	private recorder: MediaRecorder | undefined;
	private stopTimer: ReturnType<typeof setTimeout> | undefined;
	private clock: ReturnType<typeof setInterval> | undefined;
	private recorded: Blob | undefined;
	private startedAt = 0;
	private previousSubmission: { body: string; key: string } | undefined;
	private loadingRequest = 0;

	fragmentId = $state('');
	picked = $state<Record<string, Take>>({});
	restoring = $state(false);
	mode = $state<MediaMode>('idle');
	previewUrl = $state('');
	source = $state<'microphone' | 'file'>('microphone');
	name = $state('');
	format = $state<AudioFormat>('mp3');
	elapsed = $state(0);
	takes = $state<Take[]>([]);
	total = $state(0);
	offset = $state(0);
	sort = $state<Sort>('date');
	direction = $state<'asc' | 'desc'>('desc');
	listBusy = $state(false);
	listErrors = $state<Err[]>([]);
	mediaErrors = $state<Err[]>([]);
	operationErrors = $state<Err[]>([]);
	busyTakeId = $state<string | null>(null);
	deleteSelected = $state(false);
	startingPublication = $state(false);
	polling = $state(false);
	operation = $state<AcceptedOperation | null>(null);
	operationStatus = $state<PublicationOperation['status'] | null>(null);

	active = $derived.by(() => this.lines.find((line) => line.id === this.fragmentId));
	lineIndex = $derived(this.active?.index ?? -1);
	nextMissing = $derived.by(() => {
		const missing = this.lines.filter((line) => !this.picked[line.id]);
		return missing.find((line) => line.index > this.lineIndex) ?? missing[0];
	});
	range = $derived(recordingRange(this.active?.wordCount ?? 0));
	selectedCount = $derived(Object.keys(this.picked).length);
	progress = $derived.by(() =>
		this.lines.length ? Math.round((this.selectedCount / this.lines.length) * 100) : 0
	);
	isPublishing = $derived(this.startingPublication || this.operationStatus === 'Pending');

	constructor(
		readonly roleId: string,
		userId: string,
		content: Content,
		takes: ApiResult<Page<Take>>
	) {
		this.roleName = content.roles.find((role) => role.id === roleId)?.name ?? '';
		const speakers = Object.fromEntries(content.roles.map((role) => [role.id, role.name]));
		this.lines = content.segments
			.flatMap((segment) =>
				segment.fragments.flatMap((fragment, i) => {
					if (fragment.roleId !== roleId) return [];
					const prev = segment.fragments[i - 1];
					const cue = prev && { name: speakers[prev.roleId], text: prev.text };
					return [{ ...fragment, segment: segment.title, cue }];
				})
			)
			.map((line, index) => ({ ...line, index }));
		this.fragmentId = this.lines[0]?.id ?? '';
		this.storageKey = 'teremok:publication:' + userId + ':' + roleId;
		this.selectionKey = 'teremok:takes:' + userId + ':' + roleId;
		if (takes.isSuccess) {
			this.takes = takes.data.items;
			this.total = takes.data.total;
		} else this.listErrors = takes.errs;
	}

	allowDiscard() {
		return !this.previewUrl || window.confirm('Убрать несохранённый дубль?');
	}

	selectFragment(id: string) {
		if (this.mode !== 'idle' || this.fragmentId === id) return;
		if (!this.allowDiscard()) return;
		this.discard();
		this.fragmentId = id;
		this.mediaErrors = [];
	}

	setSource(source: StudioPageState['source']) {
		if (this.mode !== 'idle' || this.source === source) return;
		if (!this.allowDiscard()) return;
		this.discard();
		this.source = source;
		this.mediaErrors = [];
	}

	discard() {
		this.name = '';
		if (this.previewUrl) URL.revokeObjectURL(this.previewUrl);
		this.previewUrl = '';
		this.recorded = undefined;
		this.elapsed = 0;
	}

	private prepare(blob: Blob) {
		this.discard();
		this.recorded = blob;
		this.previewUrl = URL.createObjectURL(blob);
	}

	chooseFile(file: File | undefined) {
		if (!file || !this.allowDiscard()) return;
		this.mediaErrors = [];
		this.discard();
		if (file.size > fileLimit) {
			this.mediaErrors = [{ code: 'request.too_large', field: 'file' }];
		} else this.prepare(file);
	}

	private release() {
		clearTimeout(this.stopTimer);
		clearInterval(this.clock);
		this.stream?.getTracks().forEach((track) => track.stop());
		this.stream = undefined;
		this.recorder = undefined;
	}

	async startRecording() {
		if (this.mode !== 'idle' || !this.fragmentId || this.request.signal.aborted) return;
		if (!this.allowDiscard()) return;
		this.discard();
		this.mediaErrors = [];
		if (!navigator.mediaDevices?.getUserMedia || typeof MediaRecorder !== 'function') {
			this.mediaErrors = [{ code: 'audio.recorder_unsupported' }];
			return;
		}
		this.mode = 'requesting';
		try {
			const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
			if (this.request.signal.aborted) {
				stream.getTracks().forEach((track) => track.stop());
				return;
			}
			this.stream = stream;
			const supported = [
				'audio/webm;codecs=opus',
				'audio/ogg;codecs=opus',
				'audio/webm',
				'audio/ogg'
			];
			const mimeType = supported.find((type) => MediaRecorder.isTypeSupported(type));
			if (!mimeType) {
				this.release();
				this.mode = 'idle';
				this.mediaErrors = [{ code: 'audio.recorder_unsupported' }];
				return;
			}
			const recorder = new MediaRecorder(stream, { mimeType });
			this.recorder = recorder;
			const chunks: Blob[] = [];
			recorder.ondataavailable = (event) => {
				if (event.data.size) chunks.push(event.data);
			};
			recorder.onstop = () => {
				const duration = (performance.now() - this.startedAt) / 1000;
				this.release();
				if (this.request.signal.aborted) return;
				this.mode = 'idle';
				if (chunks.length) {
					this.prepare(new Blob(chunks, { type: recorder.mimeType }));
					this.elapsed = duration;
				} else if (!this.mediaErrors.length)
					this.mediaErrors = [{ code: 'audio.invalid', field: 'file' }];
			};
			recorder.onerror = () => {
				this.mediaErrors = [{ code: 'audio.microphone' }];
				this.release();
				this.mode = 'idle';
			};
			this.startedAt = performance.now();
			recorder.start();
			this.mode = 'recording';
			this.clock = setInterval(() => {
				this.elapsed = Math.min(
					this.range.maxSeconds,
					(performance.now() - this.startedAt) / 1000
				);
			}, 100);
			this.stopTimer = setTimeout(() => this.stopRecording(), this.range.maxSeconds * 1000);
		} catch {
			this.release();
			this.mode = 'idle';
			this.mediaErrors = [{ code: 'audio.microphone' }];
		}
	}

	stopRecording() {
		if (this.recorder?.state !== 'recording') return;
		this.mode = 'stopping';
		clearInterval(this.clock);
		clearTimeout(this.stopTimer);
		this.recorder.stop();
	}

	async saveTake() {
		if (this.mode !== 'idle' || !this.recorded || !this.fragmentId) return false;
		const name = this.name.trim();
		this.mediaErrors = [];
		if (!name || name.length > 80) {
			this.mediaErrors = [{ code: 'validation.take_name', field: 'name' }];
			return false;
		}
		if (this.recorded.size > fileLimit) {
			this.mediaErrors = [{ code: 'request.too_large', field: 'file' }];
			return false;
		}
		const form = new FormData();
		const type = this.recorded.type;
		const extension = type.includes('ogg')
			? 'ogg'
			: type.includes('wav')
				? 'wav'
				: type.includes('mpeg')
					? 'mp3'
					: 'webm';
		form.set('file', this.recorded, 'take.' + extension);
		form.set('name', name);
		form.set('format', this.format);
		this.mode = 'saving';
		try {
			const result = await apiRequest<Take>(
				fetch,
				'/api/v1/fragments/' + this.fragmentId + '/takes',
				{
					method: 'POST',
					body: form,
					signal: this.request.signal
				}
			);
			if (this.request.signal.aborted) return false;
			if (!result.isSuccess) {
				this.mediaErrors = result.errs;
				return false;
			}
			if (!this.picked[result.data.fragmentId]) this.selectTake(result.data);
			this.name = '';
			this.discard();
			await this.loadTakes(0);
			return true;
		} finally {
			this.mode = 'idle';
		}
	}

	async loadTakes(offset = this.offset) {
		const call = ++this.loadingRequest;
		this.listBusy = true;
		this.listErrors = [];
		const query = new SvelteURLSearchParams({
			sort: this.sort,
			direction: this.direction,
			limit: String(limit),
			offset: String(offset)
		});
		const result = await apiRequest<Page<Take>>(
			fetch,
			'/api/v1/roles/' + this.roleId + '/takes?' + query,
			{ signal: this.request.signal }
		);
		if (this.request.signal.aborted || call !== this.loadingRequest) return;
		this.listBusy = false;
		if (!result.isSuccess) {
			this.listErrors = result.errs;
			return;
		}
		if (offset > 0 && result.data.items.length === 0) {
			await this.loadTakes(Math.max(0, Math.floor((result.data.total - 1) / limit) * limit));
			return;
		}
		this.takes = result.data.items;
		this.total = result.data.total;
		this.offset = offset;
	}

	private saveSelection() {
		try {
			const ids = Object.values(this.picked).map((take) => take.id);
			if (ids.length) localStorage.setItem(this.selectionKey, JSON.stringify(ids));
			else localStorage.removeItem(this.selectionKey);
		} catch {
			// Storage may be disabled. The current session still works.
		}
	}

	async restoreSelection() {
		if (this.listErrors.length) return;
		let ids: unknown;
		try {
			ids = JSON.parse(localStorage.getItem(this.selectionKey) ?? 'null');
		} catch {
			return;
		}
		if (!Array.isArray(ids) || !ids.length) return;
		const missing = new SvelteSet(ids);
		const restored: Record<string, Take> = {};
		const collect = (items: Take[]) => {
			for (const take of items) {
				if (missing.delete(take.id)) restored[take.fragmentId] = take;
			}
		};
		collect(this.takes);
		this.restoring = true;
		try {
			for (
				let offset = this.takes.length;
				missing.size && offset < this.total;
				offset += 100
			) {
				const result = await apiRequest<Page<Take>>(
					fetch,
					'/api/v1/roles/' + this.roleId + '/takes?limit=100&offset=' + offset,
					{ signal: this.request.signal }
				);
				if (this.request.signal.aborted) return;
				if (!result.isSuccess) {
					this.listErrors = result.errs;
					return;
				}
				collect(result.data.items);
			}
			this.picked = restored;
			const next = this.lines.find((line) => !restored[line.id]);
			if (next) this.fragmentId = next.id;
		} finally {
			this.restoring = false;
		}
	}

	selectTake(take: Take) {
		this.picked[take.fragmentId] = take;
		this.saveSelection();
		if (!this.isPublishing) this.operationErrors = [];
	}

	deselectTake(fragmentId: string) {
		delete this.picked[fragmentId];
		this.saveSelection();
	}

	async renameTake(take: Take, rawName: string): Promise<Err[]> {
		const name = rawName.trim();
		if (!name || name.length > 80) return [{ code: 'validation.take_name', field: 'name' }];
		this.busyTakeId = take.id;
		try {
			const result = await apiRequest<Take>(fetch, '/api/v1/takes/' + take.id, {
				...jsonRequest('PATCH', { name }),
				signal: this.request.signal
			});
			if (!result.isSuccess) return result.errs;
			if (this.picked[take.fragmentId]?.id === take.id)
				this.picked[take.fragmentId] = result.data;
			if (this.sort === 'name') await this.loadTakes();
			else this.takes = this.takes.map((item) => (item.id === take.id ? result.data : item));
			return [];
		} finally {
			this.busyTakeId = null;
		}
	}

	async deleteTake(take: Take) {
		this.busyTakeId = take.id;
		this.listErrors = [];
		try {
			const result = await apiRequest(fetch, '/api/v1/takes/' + take.id, {
				method: 'DELETE',
				signal: this.request.signal
			});
			if (!result.isSuccess) {
				this.listErrors = result.errs;
				return false;
			}
			if (this.picked[take.fragmentId]?.id === take.id) this.deselectTake(take.fragmentId);
			await this.loadTakes();
			return true;
		} finally {
			this.busyTakeId = null;
		}
	}

	async publish() {
		if (this.isPublishing || this.selectedCount !== this.lines.length || !this.selectedCount)
			return;
		const input = {
			takeIds: this.lines.map((line) => this.picked[line.id].id),
			deleteSelected: this.deleteSelected
		};
		this.previousSubmission = submissionKey(this.previousSubmission, input);
		this.startingPublication = true;
		this.operationErrors = [];
		try {
			const result = await apiRequest<AcceptedOperation>(
				fetch,
				'/api/v1/roles/' + this.roleId + '/publications',
				{
					...jsonRequest('POST', input, this.previousSubmission.key),
					signal: this.request.signal
				}
			);
			if (this.request.signal.aborted) return;
			if (!result.isSuccess) this.operationErrors = result.errs;
			else {
				this.operation = result.data;
				this.operationStatus = 'Pending';
				try {
					sessionStorage.setItem(this.storageKey, result.data.id);
				} catch {
					/* Polling continues for the open page. */
				}
				await this.poll();
			}
		} finally {
			this.startingPublication = false;
		}
	}

	restorePublication() {
		if (this.request.signal.aborted) return;
		try {
			const id = sessionStorage.getItem(this.storageKey);
			if (!id || !/^[0-9a-f-]{36}$/i.test(id)) return;
			this.operation = { id, statusUrl: '/api/v1/publication-operations/' + id };
			this.operationStatus = 'Pending';
			void this.poll();
		} catch {
			/* Polling continues for new operations. */
		}
	}

	async poll() {
		if (!this.operation || this.polling || this.operationStatus !== 'Pending') return;
		this.polling = true;
		try {
			const result = await apiRequest<PublicationOperation>(fetch, this.operation.statusUrl, {
				signal: this.request.signal
			});
			if (this.request.signal.aborted) return;
			this.operationErrors = result.isSuccess ? [] : result.errs;
			if (!result.isSuccess) {
				if (
					!result.errs.some(
						(err) =>
							err.code === 'publication.not_found' || err.code === 'request.not_found'
					)
				)
					return;
				this.operationStatus = 'Failed';
			} else {
				this.operationStatus = result.data.status;
				if (result.data.status === 'Pending') return;
				if (result.data.status === 'Succeeded') {
					this.picked = {};
					this.saveSelection();
					this.deleteSelected = false;
					await this.loadTakes();
				} else
					this.operationErrors = [
						{ code: result.data.errorCode ?? 'publication.failed' }
					];
			}
			this.previousSubmission = undefined;
			try {
				sessionStorage.removeItem(this.storageKey);
			} catch {
				/* Storage may be disabled. */
			}
		} finally {
			this.polling = false;
		}
	}

	destroy() {
		this.request.abort();
		if (this.recorder) {
			this.recorder.onstop = null;
			this.recorder.ondataavailable = null;
			this.recorder.onerror = null;
			if (this.recorder.state !== 'inactive') this.recorder.stop();
		}
		this.release();
		this.discard();
	}
}
