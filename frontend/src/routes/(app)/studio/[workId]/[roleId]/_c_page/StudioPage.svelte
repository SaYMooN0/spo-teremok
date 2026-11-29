<script lang="ts">
	import { onMount, untrack } from 'svelte';
	import { resolve } from '$app/paths';
	import { useInterval } from 'runed';
	import { toast } from 'svelte-sonner';
	import {
		ArrowDown01Icon,
		ArrowLeft01Icon,
		ArrowRight01Icon,
		Cancel01Icon,
		Delete02Icon,
		Download01Icon,
		Mic01Icon,
		StopIcon,
		Upload01Icon
	} from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import DateLabel from '#lib/components/_c_shared/DateLabel.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import AudioFormatSelect from '#lib/components/_c_shared/AudioFormatSelect.svelte';
	import StatusBadge from '#lib/components/_c_shared/StatusBadge.svelte';
	import type { ApiResult } from '#lib/ts/errors/err.ts';
	import type { Content, Page, Take } from '#lib/ts/work/contracts.ts';
	import { StudioPageState } from '../studio-page-state.svelte';
	import TakeName from './TakeName.svelte';

	let {
		content,
		roleId,
		userId,
		takes
	}: {
		content: Content;
		roleId: string;
		userId: string;
		takes: ApiResult<Page<Take>>;
	} = $props();
	const state = untrack(() => new StudioPageState(roleId, userId, content, takes));
	const lineNumbers = Object.fromEntries(state.lines.map((line, index) => [line.id, index + 1]));
	const publicationBusy = $derived(state.isPublishing || state.busyTakeId !== null);
	const formatNumber = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 });
	const interval = useInterval(2500, { immediate: false, callback: () => void state.poll() });

	onMount(() => {
		state.restorePublication();
		return () => state.destroy();
	});
	$effect(() => {
		if (state.operationStatus === 'Pending') interval.resume();
		else interval.pause();
	});

	async function save(event: SubmitEvent) {
		event.preventDefault();
		if (await state.saveTake()) toast.success('Дубль сохранён');
	}

	async function deleteTake(take: Take) {
		if (publicationBusy || !window.confirm('Удалить дубль «' + take.name + '»?')) return;
		if (await state.deleteTake(take)) toast.success('Дубль удалён');
	}

	function toggleDirection() {
		state.direction = state.direction === 'asc' ? 'desc' : 'asc';
		void state.loadTakes(0);
	}
</script>

<div class="stack">
	<div>
		<a
			class="button secondary"
			href={resolve('/(public)/works/[workId]', { workId: content.workId })}
		>
			<Icon icon={ArrowLeft01Icon} size={18} />
			{content.title}
		</a>
	</div>
	<h1>Студия записи · {state.roleName}</h1>
	<section class="panel stack" aria-labelledby="record-heading">
		<h2 id="record-heading">Новый дубль</h2>
		{#if !state.lines.length}
			<p class="muted">У этой роли нет реплик.</p>
		{:else}
			<div class="field">
				<label for="studio-fragment">Реплика</label>
				<select
					id="studio-fragment"
					value={state.fragmentId}
					disabled={state.mode !== 'idle'}
					onchange={(event) => state.selectFragment(event.currentTarget.value)}
				>
					{#each state.lines as line, i (line.id)}
						<option value={line.id}>
							{i + 1}. {line.segment} · {line.text.slice(0, 66)}{line.text.length > 66
								? '…'
								: ''}
						</option>
					{/each}
				</select>
			</div>
			{#if state.active}
				<blockquote class="quote">{state.active.text}</blockquote>
				<p class="muted">
					Допустимая длительность · {formatNumber.format(
						state.range.minSeconds
					)}–{formatNumber.format(state.range.maxSeconds)} сек.
				</p>
			{/if}
			<div class="row" role="group" aria-label="Источник аудио">
				<button
					type="button"
					class="button"
					class:secondary={state.source !== 'microphone'}
					aria-pressed={state.source === 'microphone'}
					disabled={state.mode !== 'idle'}
					onclick={() => state.setSource('microphone')}
				>
					<Icon icon={Mic01Icon} size={18} /> Микрофон
				</button>
				<button
					type="button"
					class="button"
					class:secondary={state.source !== 'file'}
					aria-pressed={state.source === 'file'}
					disabled={state.mode !== 'idle'}
					onclick={() => state.setSource('file')}
				>
					<Icon icon={Upload01Icon} size={18} /> Загрузить файл
				</button>
			</div>

			<form class="stack" method="post" onsubmit={save}>
				{#if state.source === 'microphone'}
					<div class="row">
						{#if state.mode === 'recording' || state.mode === 'stopping'}
							<button
								type="button"
								class="button danger"
								disabled={state.mode === 'stopping'}
								onclick={() => state.stopRecording()}
							>
								<Icon icon={StopIcon} size={18} /> Остановить
							</button>
							<span class="recording-time">
								{formatNumber.format(state.elapsed)} сек.
							</span>
						{:else}
							<button
								type="button"
								class="button secondary"
								disabled={state.mode !== 'idle'}
								onclick={() => state.startRecording()}
							>
								<Icon icon={Mic01Icon} size={18} />
								{state.mode === 'requesting'
									? 'Подключаем микрофон…'
									: state.previewUrl
										? 'Перезаписать'
										: 'Начать запись'}
							</button>
						{/if}
					</div>
					<p class="muted">
						Запись остановится автоматически при достижении верхней границы.
					</p>
				{:else}
					<div class="field">
						<label for="studio-upload">Аудиофайл</label>
						<input
							id="studio-upload"
							class="file-picker"
							type="file"
							accept=".wav,.mp3,.ogg,.oga,.webm,audio/wav,audio/mpeg,audio/ogg,audio/webm"
							disabled={state.mode !== 'idle'}
							onchange={(event) => {
								state.chooseFile(event.currentTarget.files?.[0]);
								event.currentTarget.value = '';
							}}
						/>
						<span class="muted">WAV, MP3, OGG или WebM, до 100 МБ</span>
					</div>
				{/if}
				<Feedback errs={state.mediaErrors} field="file" />
				{#if state.previewUrl}
					<div class="row">
						<audio controls src={state.previewUrl} aria-label="Прослушать новый дубль"
						></audio>
						<button
							type="button"
							class="button secondary"
							disabled={state.mode !== 'idle'}
							onclick={() => state.discard()}
						>
							<Icon icon={Cancel01Icon} size={18} /> Убрать аудио
						</button>
					</div>
					<div class="take-fields">
						<div class="field">
							<label for="studio-name">Название дубля</label><input
								id="studio-name"
								required
								maxlength="80"
								disabled={state.mode !== 'idle'}
								bind:value={state.name}
							/><Feedback errs={state.mediaErrors} field="name" />
						</div>
						<div class="field">
							<label>
								Формат записи <AudioFormatSelect
									bind:value={state.format}
									disabled={state.mode !== 'idle'}
								/>
							</label><Feedback errs={state.mediaErrors} field="format" />
						</div>
					</div>
					<div>
						<button
							class="button"
							disabled={state.mode !== 'idle' || state.isPublishing}
						>
							{state.mode === 'saving' ? 'Сохраняем…' : 'Сохранить дубль'}
						</button>
					</div>
				{/if}
				<Feedback
					errs={state.mediaErrors.filter(
						({ field }) => !field || !['file', 'name', 'format'].includes(field)
					)}
				/>
			</form>
		{/if}
	</section>

	<section class="panel stack" aria-labelledby="takes-heading" aria-busy={state.listBusy}>
		<div class="row take-toolbar">
			<h2 id="takes-heading">Мои дубли</h2>
			<div class="row">
				<label for="studio-sort">Сортировка</label>
				<select
					id="studio-sort"
					bind:value={state.sort}
					disabled={state.busyTakeId !== null}
					onchange={() => state.loadTakes(0)}
				>
					<option value="date">По дате</option><option value="duration">
						По длине
					</option><option value="name">По имени</option>
				</select>
				<button
					type="button"
					class="icon-button"
					class:reversed={state.direction === 'asc'}
					aria-label={state.direction === 'asc'
						? 'По возрастанию. Сменить порядок'
						: 'По убыванию. Сменить порядок'}
					title={state.direction === 'asc' ? 'По возрастанию' : 'По убыванию'}
					disabled={state.busyTakeId !== null}
					onclick={toggleDirection}
				>
					<Icon icon={ArrowDown01Icon} size={18} />
				</button>
			</div>
		</div>
		{#if state.listErrors.length}
			<Feedback errs={state.listErrors} />
			<div>
				<button
					type="button"
					class="button secondary"
					disabled={state.listBusy}
					onclick={() => state.loadTakes()}
				>
					Обновить список
				</button>
			</div>
		{/if}
		{#if state.listBusy}<span class="muted" role="status">Обновляем список…</span>{/if}
		<ul class="list">
			{#each state.takes as take (take.id)}
				<li class="list-item take-item">
					<div>
						<div class="row take-details">
							<span class="badge">
								Реплика {lineNumbers[take.fragmentId] ?? '—'}
							</span><span class="muted">
								<DateLabel value={take.createdAt} /> · {formatNumber.format(
									take.durationMs / 1000
								)} сек. · {take.format.toUpperCase()}
							</span>
						</div>
						<TakeName
							name={take.name}
							busy={state.busyTakeId === take.id}
							locked={publicationBusy && state.busyTakeId !== take.id}
							onSave={(name) => state.renameTake(take, name)}
						/>
					</div>
					<div class="row">
						<audio
							controls
							preload="none"
							aria-label={'Прослушать ' + take.name}
							src={'/api/v1/takes/' + take.id + '/audio'}
						></audio>
						<a
							class="icon-button"
							href={resolve('/api/v1/[...path]?download=true', {
								path: 'takes/' + take.id + '/audio'
							})}
							aria-label={'Скачать ' + take.name}
							title="Скачать"
							download
						>
							<Icon icon={Download01Icon} size={18} />
						</a>
						<button
							type="button"
							class="icon-button delete-take"
							aria-label={'Удалить ' + take.name}
							title="Удалить дубль"
							disabled={publicationBusy}
							onclick={() => deleteTake(take)}
						>
							<Icon icon={Delete02Icon} size={18} />
						</button>
					</div>
					<label class="check-label">
						<input
							type="radio"
							name={'take-' + take.fragmentId}
							checked={state.picked[take.fragmentId]?.id === take.id}
							disabled={state.isPublishing}
							onchange={() => state.selectTake(take)}
						/>
						Выбрать для публикации
					</label>
				</li>
			{:else}
				{#if !state.listBusy && !state.listErrors.length}<li class="muted">
						Вы ещё не сохранили ни одного дубля.
					</li>{/if}
			{/each}
		</ul>
		{#if state.total > 20 || state.offset > 0}
			<nav class="pagination" aria-label="Страницы дублей">
				<button
					type="button"
					class="button secondary"
					disabled={state.offset === 0 || state.listBusy}
					onclick={() => state.loadTakes(Math.max(0, state.offset - 20))}
				>
					<Icon icon={ArrowLeft01Icon} size={16} /> Назад
				</button>
				<span class="muted">
					{state.offset + 1}–{Math.min(state.offset + 20, state.total)} из {state.total}
				</span>
				<button
					type="button"
					class="button secondary"
					disabled={state.offset + 20 >= state.total || state.listBusy}
					onclick={() => state.loadTakes(state.offset + 20)}
				>
					Далее <Icon icon={ArrowRight01Icon} size={16} />
				</button>
			</nav>
		{/if}
	</section>

	<section class="panel stack" aria-labelledby="publication-heading">
		<div class="row take-toolbar">
			<h2 id="publication-heading">Публикация роли</h2>
			{#if state.operationStatus}<StatusBadge status={state.operationStatus} />{/if}
		</div>
		<div class="field">
			<div class="row take-toolbar">
				<strong id="studio-progress">Готовность роли</strong><span>
					{state.selectedCount} из {state.lines.length} · {state.progress}%
				</span>
			</div>
			<div
				class="readiness"
				role="progressbar"
				aria-labelledby="studio-progress"
				aria-valuemin={0}
				aria-valuemax={100}
				aria-valuenow={state.progress}
				aria-valuetext={state.selectedCount + ' из ' + state.lines.length + ' реплик'}
			>
				<span style:width={state.progress + '%'}></span>
			</div>
		</div>
		<p class="muted">Выберите по одному дублю на каждую реплику роли.</p>
		{#if state.selectedCount}
			<details open={state.lines.length <= 5}>
				<summary>Выбранные дубли</summary>
				<ul class="list pick-list">
					{#each state.lines as line, i (line.id)}
						{@const chosen = state.picked[line.id]}
						{#if chosen}
							<li class="row take-toolbar">
								<span>
									<span class="muted">Реплика {i + 1} · </span>{chosen.name}
								</span><button
									class="icon-button"
									type="button"
									disabled={state.isPublishing}
									aria-label={'Снять выбор для реплики ' + (i + 1)}
									title="Снять выбор"
									onclick={() => state.deselectTake(line.id)}
								>
									<Icon icon={Cancel01Icon} size={16} />
								</button>
							</li>
						{/if}
					{/each}
				</ul>
			</details>
		{/if}
		<label class="check-label">
			<input
				type="checkbox"
				bind:checked={state.deleteSelected}
				disabled={state.isPublishing}
			/> Удалить выбранные дубли после публикации
		</label>
		<Feedback errs={state.operationErrors} />
		{#if state.operationStatus === 'Succeeded'}<p class="notice" role="status">
				Роль опубликована и доступна для сборки озвучки.
			</p>{/if}
		{#if state.operationStatus === 'Pending'}<p role="status" class="muted">
				Готовим копии выбранных дублей. Статус обновится автоматически.
			</p>{/if}
		<div>
			<button
				type="button"
				class="button"
				disabled={publicationBusy ||
					state.mode === 'saving' ||
					state.selectedCount === 0 ||
					state.selectedCount !== state.lines.length}
				onclick={() => state.publish()}
			>
				{state.isPublishing ? 'Публикуем…' : 'Опубликовать роль'}
			</button>
		</div>
	</section>
</div>

<style>
	h1 {
		margin: 0;
	}

	.take-toolbar {
		justify-content: space-between;
	}

	.quote {
		padding: 14px 16px;
		margin: 0;
		border-radius: 8px;
		background: var(--pale);
		line-height: 1.65;
		overflow-wrap: anywhere;
		white-space: pre-wrap;
	}

	.recording-time {
		color: var(--red);
		font-weight: 600;
		font-variant-numeric: tabular-nums;
	}

	.take-fields {
		display: grid;
		grid-template-columns: minmax(0, 2fr) minmax(120px, 1fr);
		align-items: start;
		gap: 16px;
		max-width: 690px;
	}

	.take-item {
		display: grid;
		gap: 4px;
	}

	.take-details {
		gap: 8px;
		margin-bottom: 6px;
	}

	.reversed {
		transform: scaleY(-1);
	}

	.delete-take {
		color: var(--red);
	}

	.readiness {
		height: 12px;
		overflow: hidden;
		border-radius: 10px;
		background: var(--pale);
	}

	.readiness span {
		display: block;
		height: 100%;
		border-radius: inherit;
		background: var(--green);
		transition: width 180ms ease-out;
	}

	.pick-list {
		margin-top: 8px;
	}

	summary {
		font-weight: 600;
		cursor: pointer;
	}

	@media (width <= 480px) {
		.take-fields {
			grid-template-columns: 1fr;
		}
	}

	@media (prefers-reduced-motion: reduce) {
		.readiness span {
			transition: none;
		}
	}
</style>
