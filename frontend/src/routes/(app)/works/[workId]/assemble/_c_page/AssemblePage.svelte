<script lang="ts">
	import { resolve } from '$app/paths';
	import { AlertCircleIcon, ArrowLeft01Icon } from '@hugeicons/core-free-icons';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import RenderCard from '#lib/components/_c_pages_shared/RenderCard.svelte';
	import { audioFormats } from '#lib/ts/media/recording-duration.ts';
	import type { Content, Page, PublicWork, RolePublication } from '#lib/ts/work/contracts.ts';
	import type { ApiResult } from '#lib/ts/errors/err.ts';
	import { untrack } from 'svelte';
	import { AssemblePageState } from '../assemble-page-state.svelte.ts';

	let {
		workId,
		work,
		content,
		publications
	}: {
		workId: string;
		work: PublicWork;
		content: Content;
		publications: Record<string, ApiResult<Page<RolePublication>>>;
	} = $props();
	const state = untrack(
		() =>
			new AssemblePageState(
				workId,
				content.roles.map((role) => role.id),
				publications
			)
	);
	const titles = $derived(
		Object.fromEntries(content.segments.map((segment) => [segment.id, segment.title]))
	);
	const date = new Intl.DateTimeFormat('ru-RU', {
		dateStyle: 'short',
		timeStyle: 'short',
		timeZone: 'UTC'
	});
	$effect(() => () => state.dispose());
	$effect(() => {
		if (!state.waiting) return;
		const controller = new AbortController();
		let active = false;
		async function poll() {
			if (active) return;
			active = true;
			try {
				await state.update(controller.signal);
			} finally {
				active = false;
			}
		}
		void poll();
		const timer = setInterval(() => void poll(), 2000);
		return () => {
			clearInterval(timer);
			controller.abort();
		};
	});
</script>

<div class="stack">
	<a class="back" href={resolve('/(public)/works/[workId]', { workId })}>
		<Icon icon={ArrowLeft01Icon} size={17} /> К произведению
	</a>
	<div class="page-heading">
		<div>
			<h1>Собрать озвучку</h1>
			<span class="muted">{work.title}</span>
		</div>
	</div>
	<form
		class="render-layout"
		onsubmit={(event) => {
			event.preventDefault();
			void state.create();
		}}
	>
		<section class="panel stack" aria-labelledby="voices-heading">
			<h2 id="voices-heading">Озвучки ролей</h2>
			<p class="muted">Выберите одну опубликованную озвучку для каждой роли.</p>
			{#each content.roles as role (role.id)}
				{@const available = state.options[role.id]}
				<section class="stack role">
					{#if available?.isSuccess && available.data.items.length}
						<div class="role-field">
							<label for={'role-' + role.id}>{role.name}</label>
							<select
								id={'role-' + role.id}
								bind:value={state.selection[role.id]}
								required
								disabled={state.waiting || state.busy}
							>
								<option value="">Выбрать озвучку</option>
								{#each available.data.items as item (item.id)}
									<option value={item.id}>
										{item.displayName} · {date.format(new Date(item.createdAt))}
									</option>
								{/each}
							</select>
						</div>
						{#if available.data.items.length < available.data.total}
							<div>
								<button
									class="button secondary"
									type="button"
									disabled={state.loadingRole[role.id]}
									onclick={() => state.loadOptions(role.id)}
								>
									{state.loadingRole[role.id] ? 'Загружаем…' : 'Ещё озвучки'}
								</button>
							</div>
						{/if}
					{:else}
						<h3>{role.name}</h3>
						{#if available?.isSuccess}
							<div class="notice row">
								<Icon icon={AlertCircleIcon} size={18} /> Для роли ещё нет озвучки.
								<a
									class="link"
									href={resolve('/(app)/studio/[workId]/[roleId]', {
										workId,
										roleId: role.id
									})}
								>
									Записать роль
								</a>
							</div>
						{:else if available}<Feedback errs={available.errs} />{/if}
						<div>
							<button
								class="button secondary"
								type="button"
								disabled={state.loadingRole[role.id]}
								onclick={() => state.loadOptions(role.id)}
							>
								{state.loadingRole[role.id] ? 'Загружаем…' : 'Проверить ещё раз'}
							</button>
						</div>
					{/if}
					<Feedback errs={state.optionErrors[role.id]} />
				</section>
			{:else}
				<p class="muted">У произведения пока нет ролей.</p>
			{/each}
		</section>
		<section class="panel stack render-options" aria-labelledby="options-heading">
			<h2 id="options-heading">Параметры сборки</h2>
			<div class="field">
				<label for="render-format">Формат</label>
				<select
					id="render-format"
					bind:value={state.format}
					disabled={state.waiting || state.busy}
				>
					{#each audioFormats as format (format)}<option value={format}>
							{format.toUpperCase()}
						</option>{/each}
				</select>
			</div>
			<fieldset class="field modes" disabled={state.waiting || state.busy}>
				<legend>Файлы</legend>
				<label class="mode" class:selected={!state.split}>
					<input
						type="radio"
						name="render-split"
						value={false}
						bind:group={state.split}
					/> Один файл
				</label>
				<label class="mode" class:selected={state.split}>
					<input type="radio" name="render-split" value={true} bind:group={state.split} /> По
					сегментам
				</label>
			</fieldset>
			<Feedback errs={state.errors} />
			<button class="button" disabled={!state.ready || state.waiting || state.busy}>
				{state.busy
					? 'Отправляем…'
					: state.waiting
						? 'Сборка выполняется…'
						: 'Начать сборку'}
			</button>
		</section>
	</form>
	{#if state.tracking}
		<section class="panel stack" aria-live="polite">
			<h2>Результат сборки</h2>
			{#if state.job}<RenderCard render={state.job} segmentTitles={titles} />
			{:else}<p role="status">Сборка поставлена в очередь…</p>{/if}
			<Feedback errs={state.statusErrors} />
			<div><a class="link" href={resolve('/(app)/renders')}>Мои сборки</a></div>
		</section>
	{/if}
</div>

<style>
	.page-heading {
		margin-bottom: 0;
	}

	.render-layout {
		display: grid;
		grid-template-columns: minmax(0, 1fr) minmax(16rem, 23rem);
		align-items: start;
		gap: 1.75rem;
	}

	.role {
		padding-top: 1rem;
		border-top: 1px solid var(--line);
	}

	.role-field {
		display: grid;
		grid-template-columns: minmax(0, 1fr) minmax(0, 19rem);
		align-items: center;
		gap: 0.75rem;
	}

	.role-field label {
		font-weight: 600;
		overflow-wrap: anywhere;
	}

	.role-field select {
		width: 100%;
	}

	.modes {
		min-inline-size: 0;
		padding: 0;
		margin: 0;
		border: 0;
	}

	.modes legend {
		padding: 0;
		margin-bottom: 0.5rem;
		font-size: 0.9375rem;
		font-weight: 600;
	}

	.mode {
		display: flex;
		align-items: center;
		gap: 0.625rem;
		padding: 0.875rem;
		border: 1px solid var(--line);
		border-radius: 0.625rem;
	}

	.mode.selected {
		border-color: #acc5b2;
		background: #f5faf5;
	}

	@media (width <= 1100px) {
		.render-layout {
			grid-template-columns: minmax(0, 1fr) minmax(14rem, 19rem);
			gap: 1.125rem;
		}

		.role-field {
			grid-template-columns: minmax(0, 1fr);
		}
	}

	@media (width <= 875px) {
		.render-layout {
			grid-template-columns: minmax(0, 1fr);
		}
	}
</style>
