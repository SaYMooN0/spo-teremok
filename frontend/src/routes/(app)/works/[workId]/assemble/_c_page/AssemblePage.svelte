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
	<div>
		<a class="button secondary" href={resolve('/(public)/works/[workId]', { workId })}>
			<Icon icon={ArrowLeft01Icon} size={18} /> К произведению
		</a>
	</div>
	<div class="page-heading">
		<div>
			<h1>Собрать озвучку</h1>
			<span class="muted">{work.title}</span>
		</div>
	</div>
	<form
		class="panel stack"
		onsubmit={(event) => {
			event.preventDefault();
			void state.create();
		}}
	>
		<h2>Озвучки ролей</h2>
		<p class="muted">Выберите одну опубликованную озвучку для каждой роли.</p>
		{#each content.roles as role (role.id)}
			{@const available = state.options[role.id]}
			<section class="stack role">
				{#if available?.isSuccess && available.data.items.length}
					<div class="field">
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
		{/each}
		<div class="row">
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
			<div class="field">
				<label for="render-split">Файлы</label>
				<select
					id="render-split"
					bind:value={state.split}
					disabled={state.waiting || state.busy}
				>
					<option value={false}>Один файл</option>
					<option value={true}>По сегментам</option>
				</select>
			</div>
		</div>
		<Feedback errs={state.errors} />
		<div>
			<button class="button" disabled={!state.ready || state.waiting || state.busy}>
				{state.busy ? 'Отправляем…' : 'Начать сборку'}
			</button>
		</div>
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
	.role {
		padding-bottom: 12px;
		border-bottom: 1px solid var(--line);
	}
</style>
