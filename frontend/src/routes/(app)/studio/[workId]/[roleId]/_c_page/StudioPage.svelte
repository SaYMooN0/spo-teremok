<script lang="ts">
	import { onMount, untrack } from 'svelte';
	import { resolve } from '$app/paths';
	import { beforeNavigate, goto } from '$app/navigation';
	import { useInterval } from 'runed';
	import { toast } from 'svelte-sonner';
	import {
		ArrowLeft01Icon,
		Cancel01Icon,
		HeadphonesIcon,
		Mic01Icon,
		StopIcon,
		Upload01Icon
	} from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import ScriptLine from '#lib/components/_c_shared/ScriptLine.svelte';
	import AudioFormatSelect from '#lib/components/_c_shared/AudioFormatSelect.svelte';
	import StatusBadge from '#lib/components/_c_shared/StatusBadge.svelte';
	import type { ApiResult } from '#lib/ts/errors/err.ts';
	import type { Content, Page, Take } from '#lib/ts/work/contracts.ts';
	import { StudioPageState } from '../studio-page-state.svelte';
	import StudioTakes from './StudioTakes.svelte';
	import StudioFragments from './StudioFragments.svelte';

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
	const publicationBusy = $derived(state.isPublishing || state.busyTakeId !== null);
	const formatNumber = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 });
	const interval = useInterval(2500, { immediate: false, callback: () => void state.poll() });

	onMount(() => {
		void state.restoreSelection().then(() => state.restorePublication());
		return () => state.destroy();
	});
	beforeNavigate(({ cancel, willUnload }) => {
		if (!state.previewUrl && state.mode === 'idle') return;
		if (willUnload || !window.confirm('Покинуть студию? Несохранённая запись будет потеряна.'))
			cancel();
	});
	$effect(() => {
		if (state.operationStatus === 'Pending') interval.resume();
		else interval.pause();
	});

	async function save(event: SubmitEvent) {
		event.preventDefault();
		if (await state.saveTake()) toast.success('Дубль сохранён');
	}
</script>

{#if state.restoring}<p role="status">Восстанавливаем выбранные дубли…</p>{/if}
<div class="stack" inert={state.restoring}>
	<a class="back" href={resolve('/(public)/works/[workId]', { workId: content.workId })}>
		<Icon icon={ArrowLeft01Icon} size={17} /> К произведению
	</a>
	<div class="page-heading studio-heading">
		<div>
			<h1>Студия записи</h1>
			<p class="muted">{content.title}</p>
		</div>
		<a
			class="button secondary"
			href={resolve('/(app)/works/[workId]/assemble', { workId: content.workId })}
		>
			<Icon icon={HeadphonesIcon} size={18} /> Собрать озвучку
		</a>
	</div>
	<div class="panel recording-top">
		<div class="field">
			<label for="studio-role">Роль</label>
			<select
				id="studio-role"
				value={roleId}
				disabled={state.mode !== 'idle' || publicationBusy}
				onchange={(event) => {
					const selected = event.currentTarget.value;
					event.currentTarget.value = roleId;
					void goto(
						resolve('/(app)/studio/[workId]/[roleId]', {
							workId: content.workId,
							roleId: selected
						})
					);
				}}
			>
				{#each content.roles as role (role.id)}<option value={role.id}>
						{role.name}
					</option>{/each}
			</select>
		</div>
		<div class="field progress-block">
			<div class="row take-toolbar">
				<strong id="studio-progress">Готовность роли</strong>
				<span class="muted">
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
		<a class="button secondary" href="#publication-heading">К публикации</a>
	</div>
	<div class="recording-layout">
		<StudioFragments {state} />
		<div class="stack recording-main">
			<section class="panel stack" aria-labelledby="record-heading">
				<div class="row take-toolbar">
					<h2 id="record-heading">
						Реплика {state.lineIndex + 1} из {state.lines.length}
					</h2>
					{#if state.nextMissing && state.nextMissing.id !== state.fragmentId}
						<button
							type="button"
							class="link"
							disabled={state.mode !== 'idle'}
							onclick={() => state.selectFragment(state.nextMissing!.id)}
						>
							Без дубля · к реплике №{state.nextMissing.index + 1}
						</button>
					{/if}
				</div>
				{#if !state.lines.length}
					<p class="muted">У этой роли нет реплик.</p>
				{:else}
					{#if state.active}
						<p class="muted">{state.active.segment} · {state.roleName}</p>
						{#if state.active.cue}
							<details>
								<summary>Предыдущая реплика · {state.active.cue.name}</summary>
								<p class="muted"><ScriptLine text={state.active.cue.text} /></p>
							</details>
						{/if}
						<blockquote class="quote">
							<ScriptLine text={state.active.text} />
						</blockquote>
						{#if state.active.text.includes('[')}
							<p class="muted">Ремарки в скобках читать не нужно.</p>
						{/if}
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
								Через {formatNumber.format(state.range.maxSeconds)} сек. запись остановится
								сама.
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
								<audio
									controls
									src={state.previewUrl}
									aria-label="Прослушать новый дубль"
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

			<StudioTakes {state} />

			<section class="panel stack" aria-labelledby="publication-heading">
				<div class="row take-toolbar">
					<h2 id="publication-heading">Публикация роли</h2>
					{#if state.operationStatus}<StatusBadge status={state.operationStatus} />{/if}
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
											<span class="muted">
												Реплика {i + 1} ·
											</span>{chosen.name}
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
	</div>
</div>

<style>
	.studio-heading {
		margin-bottom: 0;
	}

	.recording-top {
		display: grid;
		grid-template-columns: minmax(10rem, 1fr) minmax(13rem, 1.25fr) auto;
		align-items: center;
		gap: 1.5rem;
	}

	.progress-block {
		font-size: 0.9375rem;
		font-variant-numeric: tabular-nums;
	}

	.recording-layout {
		display: grid;
		grid-template-columns: minmax(14rem, 19.5rem) minmax(0, 1fr);
		align-items: start;
		gap: 1.75rem;
	}

	.recording-main {
		gap: 1.5rem;
	}

	.take-toolbar {
		justify-content: space-between;
	}

	.quote {
		min-height: 8.75rem;
		padding: clamp(1rem, 3vw, 2rem);
		margin: 0;
		border-radius: 0.625rem;
		background: #f7f9f5;
		color: #4b5d50;
		font-family: Georgia, serif;
		font-size: clamp(1.25rem, 2.25vw, 1.625rem);
		line-height: 1.7;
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

	.readiness {
		height: 0.375rem;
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

	@media (width <= 1150px) {
		.recording-layout {
			grid-template-columns: minmax(12rem, 15.75rem) minmax(0, 1fr);
			gap: 1.125rem;
		}
	}

	@media (width <= 975px) {
		.recording-layout {
			grid-template-columns: minmax(0, 1fr);
		}
	}

	@media (width <= 650px) {
		.recording-top {
			grid-template-columns: minmax(0, 1fr);
			gap: 1.125rem;
		}

		.recording-top .button {
			justify-self: start;
		}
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
