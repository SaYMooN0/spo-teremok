<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { page } from '$app/state';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
	import RenderCard from '#lib/components/_c_pages_shared/RenderCard.svelte';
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
		{loading ? 'Обновляем…' : 'Обновить'}
	</button>
</div>
{#if !data.list.isSuccess}
	<div class="panel"><Feedback errs={data.list.errs} /></div>
{:else if !data.list.data.items.length}
	<section class="panel stack">
		<h2>Сборок пока нет</h2>
		<div>
			<a class="button secondary" href={resolve('/(public)/works')}>Подобрать произведение</a>
		</div>
	</section>
{:else}
	<section class="panel stack">
		{#each data.list.data.items as render (render.id)}
			<div class="stack">
				<RenderCard {render} title={data.titles[render.workId]} />
				<div>
					<a
						class="link"
						href={resolve('/(public)/works/[workId]', { workId: render.workId })}
					>
						Открыть произведение
					</a>
				</div>
			</div>
		{/each}
		<Pagination
			total={data.list.data.total}
			offset={data.offset}
			url={new URL(page.url.href)}
		/>
	</section>
{/if}
