<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { page } from '$app/state';
	import { HeadphonesIcon, ReloadIcon } from '@hugeicons/core-free-icons';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
	import RenderCard from '#lib/components/_c_pages_shared/RenderCard.svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
	const pending = $derived(
		data.list.isSuccess &&
			data.list.data.items.some((job) => ['Queued', 'Running'].includes(job.status))
	);
	let loading = $state(false);

	async function reload() {
		if (loading) return;
		loading = true;
		try {
			await invalidateAll();
		} finally {
			loading = false;
		}
	}

	$effect(() => {
		if (pending) {
			const timer = setInterval(() => void reload(), 2500);
			return () => clearInterval(timer);
		}
	});
</script>

<svelte:head><title>Мои сборки — Теремок</title></svelte:head>
<div class="page-heading">
	<h1>Мои сборки</h1>
	<button class="button secondary" type="button" onclick={reload} disabled={loading}>
		<Icon icon={ReloadIcon} size={18} />
		{loading ? 'Обновляем…' : 'Обновить'}
	</button>
</div>
{#if !data.list.isSuccess}
	<div class="panel"><Feedback errs={data.list.errs} /></div>
{:else if !data.list.data.items.length}
	<section class="panel empty">
		<Icon icon={HeadphonesIcon} size={34} />
		<h2>Сборок пока нет</h2>
		<a class="button secondary" href={resolve('/(public)/works')}>Подобрать произведение</a>
	</section>
{:else}
	<div class="stack">
		<section class="panel render-table" aria-label="История сборок" aria-busy={loading}>
			<div class="table-labels" aria-hidden="true">
				<span>Произведение</span><span>Формат</span><span>Дата</span><span>
					Статус
				</span><span></span>
			</div>
			{#each data.list.data.items as render (render.id)}
				<RenderCard {render} title={data.titles[render.workId]} disclosure />
			{/each}
		</section>
		<Pagination total={data.list.data.total} offset={data.offset} url={page.url} />
	</div>
{/if}

<style>
	.empty {
		display: grid;
		justify-items: center;
		gap: 1.125rem;
		padding-block: 3.25rem;
		color: var(--muted);
		text-align: center;
	}

	.empty h2 {
		color: #33483a;
	}

	.render-table {
		padding: 0;
		overflow: hidden;
	}

	.table-labels {
		display: grid;
		grid-template-columns:
			minmax(0, 2fr) minmax(3.5rem, 0.5fr) minmax(5.5rem, 1fr) minmax(6rem, 1fr)
			16px;
		gap: 0.875rem;
		padding: 1rem 1.125rem;
		border-bottom: 1px solid var(--line);
		background: #fafbf9;
		color: var(--muted);
		font-size: 0.875rem;
		font-weight: 600;
	}

	@media (width <= 760px) {
		.table-labels {
			display: none;
		}
	}
</style>
