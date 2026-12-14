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
	import StudioDivider from './StudioDivider.svelte';
	import StudioPublication from './StudioPublication.svelte';
	import type { ApiResult } from '#lib/ts/errors/err.ts';
	import type { Content, TakePage } from '#lib/ts/work/contracts.ts';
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
		takes: ApiResult<TakePage>;
	} = $props();
	const state = untrack(() => new StudioPageState(roleId, userId, content, takes));
	const sources = [
		{ value: 'microphone', label: 'Микрофон', icon: Mic01Icon },
		{ value: 'file', label: 'Файл', icon: Upload01Icon }
	] as const;
	const publicationBusy = $derived(state.isPublishing || state.busyTakeId !== null);
	const formatNumber = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 });
	const interval = useInterval(2500, { immediate: false, callback: () => void state.poll() });

	onMount(() => {
		void state.resume(userId);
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

{#if state.restoring}<p role="status">Переносим выбор дублей в аккаунт…</p>{/if}
<div class="studio" inert={state.restoring}>
	<header class="studio-heading">
		<div class="heading-title">
			<a class="back" href={resolve('/(public)/works/[workId]', { workId: content.workId })}>
				<Icon icon={ArrowLeft01Icon} size={17} />
				{content.title}
			</a>

			<h1>Студия записи</h1>
		</div>
		<a
			class="button secondary assemble"
			aria-label="Собрать озвучку"
			href={resolve('/(app)/works/[workId]/assemble', { workId: content.workId })}
		>
			<Icon icon={HeadphonesIcon} size={18} /> <span>Собрать озвучку</span>
		</a>
	</header>
	<div class="panel recording-top">
		<div class="field role">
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
		<StudioPublication {state} />
	</div>
	<div
		class="recording-layout"
		class:collapsed={state.collapsed}
		style:--sidebar-size={state.sidebarWidth + '%'}
	>
		<div class="recording-main" style:--recorder-size={state.recorderHeight + '%'}>
			<section
				class="panel recorder"
				class:has-errors={state.mediaErrors.length > 0}
				aria-labelledby="record-heading"
			>
				<div class="row take-toolbar">
					<h2 id="record-heading">{state.active?.segment ?? 'Новый дубль'}</h2>
					{#if state.active}
						<fieldset class="source-switch" disabled={state.mode !== 'idle'}>
							<legend class="sr-only">Источник аудио</legend>
							{#each sources as source (source.value)}
								<label>
									<input
										type="radio"
										class="sr-only"
										name="source"
										value={source.value}
										checked={state.source === source.value}
										onclick={(event) => {
											state.setSource(source.value);
											if (state.source !== source.value)
												event.preventDefault();
										}}
									/>
									<span>
										<Icon icon={source.icon} size={17} />{source.label}
									</span>
								</label>
							{/each}
						</fieldset>
					{/if}
				</div>
				{#if !state.active}
					<p class="muted">У этой роли нет реплик.</p>
				{:else}
					<div class="script">
						<div class="row take-toolbar">
							<strong>Реплика {state.activeIndex + 1} из {state.lines.length}</strong>
							{#if state.nextMissing && state.nextMissing.id !== state.fragmentId}
								<button
									type="button"
									class="link"
									disabled={state.mode !== 'idle' || !!state.busyTakeId}
									onclick={() => state.selectFragment(state.nextMissing!.id)}
								>
									Без дубля · №{state.nextMissing.index + 1}
								</button>
							{/if}
							<span>
								{formatNumber.format(state.range.minSeconds)}–{formatNumber.format(
									state.range.maxSeconds
								)} сек.
							</span>
						</div>
						{#key state.fragmentId}
							<div class="script-scroll">
								{#if state.active.cue}
									<details>
										<summary>
											Предыдущая реплика · {state.active.cue.name}
										</summary>
										<p><ScriptLine text={state.active.cue.text} /></p>
									</details>
								{/if}
								<blockquote><ScriptLine text={state.active.text} /></blockquote>
								{#if state.active.text.includes('[')}
									<small class="muted">Ремарки в скобках читать не нужно.</small>
								{/if}
							</div>
						{/key}
					</div>
					<form class="stack" method="post" onsubmit={save}>
						<div class="row capture">
							{#if state.source === 'microphone'}
								{#if state.mode === 'recording' || state.mode === 'stopping'}
									<button
										type="button"
										class="button danger"
										disabled={state.mode === 'stopping'}
										onclick={() => state.stopRecording()}
									>
										<Icon icon={StopIcon} size={18} /> Остановить
									</button>
									<span class="recording-time" role="timer">
										{state.elapsed.toFixed(1).replace('.', ',')} / {formatNumber.format(
											state.range.maxSeconds
										)} сек.
									</span>
									<progress
										aria-label="Длительность записи"
										value={state.elapsed}
										max={state.range.maxSeconds}
									></progress>
								{:else}
									<button
										type="button"
										class="button"
										class:secondary={!!state.previewUrl}
										disabled={state.mode !== 'idle'}
										onclick={() => state.startRecording()}
									>
										<span class="record-dot"></span>
										{state.mode === 'requesting'
											? 'Подключаем микрофон…'
											: state.previewUrl
												? 'Перезаписать'
												: 'Начать запись'}
									</button>
									{#if !state.previewUrl}<span class="muted">
											Автостоп через {formatNumber.format(
												state.range.maxSeconds
											)} сек.
										</span>{/if}
								{/if}
							{:else}
								<input
									id="studio-upload"
									type="file"
									class="sr-only"
									accept=".wav,.mp3,.ogg,.oga,.webm,audio/wav,audio/mpeg,audio/ogg,audio/webm"
									disabled={state.mode !== 'idle'}
									onchange={(event) => {
										state.chooseFile(event.currentTarget.files?.[0]);
										event.currentTarget.value = '';
									}}
								/>
								<label
									for="studio-upload"
									class="button"
									class:secondary={!!state.previewUrl}
								>
									<Icon icon={Upload01Icon} size={18} />{state.previewUrl
										? 'Заменить файл'
										: 'Выбрать файл'}
								</label>
								{#if !state.previewUrl}<span class="muted">
										WAV, MP3, OGG или WebM · до 100 МБ
									</span>{/if}
							{/if}
							{#if state.previewUrl}<audio
									controls
									src={state.previewUrl}
									aria-label="Прослушать новый дубль"
								></audio>
								<button
									type="button"
									class="icon-button"
									aria-label="Убрать аудио"
									title="Убрать аудио"
									disabled={state.mode !== 'idle'}
									onclick={() => state.discard()}
								>
									<Icon icon={Cancel01Icon} size={18} />
								</button>{/if}
						</div>
						<Feedback errs={state.mediaErrors} field="file" />
						{#if state.previewUrl}
							<div class="take-fields">
								<div class="field">
									<label for="studio-name">Название дубля</label><input
										id="studio-name"
										placeholder={state.defaultName}
										onfocus={(event) => {
											if (state.name === state.defaultName)
												event.currentTarget.select();
										}}
										maxlength="80"
										disabled={state.mode !== 'idle'}
										bind:value={state.name}
									/><Feedback errs={state.mediaErrors} field="name" />
								</div>
								<div class="field">
									<label>
										Формат <AudioFormatSelect
											bind:value={state.format}
											disabled={state.mode !== 'idle'}
										/>
									</label><Feedback errs={state.mediaErrors} field="format" />
								</div>
								<button
									class="button"
									disabled={state.mode !== 'idle' || state.selectionBusy}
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

			<StudioDivider
				label="Высота блока записи"
				bind:value={state.recorderHeight}
				initial={55}
				min={30}
				max={78}
			/>
			<StudioTakes {state} />
		</div>
		{#if !state.collapsed}
			<StudioDivider
				vertical
				label="Ширина панели реплик"
				bind:value={state.sidebarWidth}
				initial={28}
				min={18}
				max={42}
			/>
		{:else}
			<div></div>
		{/if}
		<StudioFragments {state} />
	</div>
</div>

<style>
	.studio {
		display: grid;
		gap: clamp(0.625rem, 1.6vh, 1.125rem);
		min-width: 0;
		height: 100%;
		grid-template-rows: auto auto minmax(0, 1fr);
	}

	.studio-heading,
	.take-toolbar {
		display: flex;
		justify-content: space-between;
		align-items: center;
		gap: 0.75rem;
	}

	.heading-title {
		min-width: 0;
	}

	.back {
		max-width: 100%;
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	h1 {
		font-size: 1.875rem;
	}

	.assemble {
		flex: none;
	}

	.recording-top {
		display: grid;
		grid-template-columns: minmax(10rem, 1fr) minmax(14rem, 1.25fr) auto;
		align-items: center;
		gap: 1.5rem;
		padding: 0.875rem 1.25rem;
	}

	.role {
		grid-template-columns: auto minmax(0, 1fr);
		align-items: center;
		gap: 0.875rem;
	}

	.progress-block {
		font-size: 0.9375rem;
		font-variant-numeric: tabular-nums;
	}

	.recording-layout {
		display: grid;
		grid-template-columns: minmax(0, 1fr) 16px clamp(
				16rem,
				var(--sidebar-size),
				max(16rem, 100% - 35rem)
			);
		min-height: 0;
	}

	.recording-layout:not(:has(button:active)) {
		transition: grid-template-columns 180ms ease;
	}

	.recording-layout.collapsed {
		grid-template-columns: minmax(0, 1fr) 16px 4.25rem;
	}

	.recording-main {
		display: flex;
		flex-direction: column;
		min-width: 0;
		min-height: 0;
	}

	.recorder {
		display: grid;
		flex: none;
		grid-template-rows: auto minmax(0, 1fr) auto;
		gap: 0.875rem;
		height: clamp(16rem, var(--recorder-size), max(16rem, 100% - 10rem));
		padding: 1rem 1.25rem;
	}

	.recorder:has(.take-fields) {
		min-height: min(21.5rem, calc(100% - 8rem));
	}

	.recorder.has-errors {
		min-height: min(25rem, calc(100% - 7rem));
	}

	form.stack {
		gap: 0.625rem;
	}

	.source-switch {
		display: grid;
		grid-template-columns: repeat(2, 1fr);
		gap: 0.25rem;
		min-width: 0;
		padding: 0.25rem;
		margin: 0;
		border: 1px solid #dce5df;
		border-radius: 0.875rem;
		background: #edf2ef;
	}

	.source-switch span {
		display: flex;
		justify-content: center;
		align-items: center;
		gap: 0.5rem;
		min-height: 2.125rem;
		padding: 0.375rem 1rem;
		border-radius: 0.625rem;
		color: #53645a;
		font-size: 0.9375rem;
		font-weight: 600;
		cursor: pointer;
	}

	.source-switch input:checked + span {
		background: white;
		color: var(--green-hover);
		box-shadow: 0 1px 4px #1838242b;
	}

	.source-switch input:focus-visible + span {
		outline: 2px solid var(--green);
	}

	.source-switch input:disabled + span {
		cursor: default;
	}

	.source-switch input:disabled:not(:checked) + span {
		opacity: 0.55;
	}

	.source-switch label:hover input:enabled + span {
		color: var(--green-hover);
	}

	.script {
		display: flex;
		flex-direction: column;
		gap: 0.625rem;
		min-height: 0;
		padding: 1rem 1.25rem;
		border-radius: 0.75rem;
		background: #f3f7f2;
		color: #293f30;
	}

	.script .row {
		gap: 0.5rem;
		color: var(--green-hover);
		font-size: 0.9375rem;
		font-variant-numeric: tabular-nums;
	}

	.script-scroll {
		flex: 1;
		min-height: 0;
		overflow: auto;
		overscroll-behavior: contain;
		scrollbar-width: thin;
		overflow-wrap: anywhere;
	}

	.script-scroll details {
		margin-bottom: 0.4rem;
		color: var(--muted);
		font-size: 0.875rem;
	}

	blockquote {
		margin: 0;
		font-family: Georgia, serif;
		font-size: clamp(1.375rem, 2.25vw, 1.75rem);
		line-height: 1.5;
		overflow-wrap: anywhere;
		white-space: pre-wrap;
	}

	.capture {
		gap: 0.75rem 1rem;
		font-size: 0.9375rem;
	}

	.capture .button {
		min-height: 2.75rem;
		padding-inline: 1rem;
	}

	#studio-upload:focus-visible + label {
		outline: 2px solid var(--green);
		outline-offset: 4px;
	}

	#studio-upload:enabled + label {
		cursor: pointer;
	}

	#studio-upload:disabled + label {
		opacity: 0.48;
	}

	.record-dot {
		width: 0.75rem;
		height: 0.75rem;
		border-radius: 50%;
		background: currentcolor;
	}

	progress {
		flex: 1;
		min-width: 5rem;
		accent-color: var(--red);
	}

	.capture audio {
		flex: 1;
		min-width: 10rem;
		max-width: 100%;
	}

	.capture .icon-button {
		flex: none;
	}

	.recording-time {
		color: var(--red);
		font-weight: 600;
		font-variant-numeric: tabular-nums;
	}

	.take-fields {
		display: grid;
		grid-template-columns: minmax(0, 1fr) 7rem auto;
		align-items: end;
		gap: 0.875rem;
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

	@media (height <= 760px) {
		.studio-heading {
			gap: 0.5rem;
		}

		.heading-title {
			display: flex;
			align-items: center;
			gap: 1rem;
		}

		h1 {
			order: -1;
			flex: none;
			font-size: 1.5rem;
		}

		.recording-top {
			padding-block: 0.5rem;
		}

		.recorder {
			gap: 0.625rem;
			padding: 0.75rem 1rem;
		}

		.script {
			gap: 0.375rem;
			padding: 0.75rem 1rem;
		}

		blockquote {
			font-size: 1.375rem;
		}
	}

	@media (width <= 990px), (height <= 620px) {
		.studio,
		.recording-layout,
		.recording-layout.collapsed,
		.recording-main {
			display: flex;
			flex-direction: column;
			gap: 0.875rem;
			height: auto;
		}

		.recording-layout.collapsed > div:empty,
		.assemble span {
			display: none;
		}

		.recording-top {
			grid-template-columns: minmax(0, 1fr) auto;
			gap: 0.75rem;
			padding: 1rem;
		}

		.role {
			grid-template-columns: minmax(0, 1fr);
			gap: 0.25rem;
		}

		.progress-block {
			grid-column: 1 / -1;
			grid-row: 2;
		}

		.recorder,
		.recorder:has(.take-fields),
		.recorder.has-errors {
			gap: 0.75rem;
			height: auto;
			min-height: 0;
			padding: 1rem;
			grid-template-rows: auto auto auto;
		}

		.take-toolbar {
			flex-wrap: wrap;
		}

		.take-fields {
			grid-template-columns: minmax(0, 1fr);
		}

		.script {
			padding: 0.875rem;
		}

		.script-scroll {
			flex: auto;
			max-height: 45dvh;
		}

		blockquote {
			font-size: 1.25rem;
		}
	}
</style>
