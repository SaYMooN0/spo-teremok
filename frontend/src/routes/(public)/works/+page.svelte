<script lang="ts">
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { ArrowRight01Icon, BookOpen01Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import DateLabel from '#lib/components/_c_shared/DateLabel.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
	import WorkSearch from '#lib/components/_c_pages_shared/WorkSearch.svelte';
	import type { PageProps } from './$types';
	let { data }: PageProps = $props();
</script>

<svelte:head><title>Библиотека — Теремок</title></svelte:head>
<div class="page-heading"><h1>Библиотека</h1></div>
<div class="stack">
	<section class="panel">
		<WorkSearch search={data.search} sort={data.sort} direction={data.direction} />
	</section>
	{#if !data.list.isSuccess}
		<section class="panel stack">
			<Feedback errs={data.list.errs} />
			<div>
				<a
					class="button secondary"
					href={resolve(`/(public)/works?${page.url.searchParams}`)}
					data-sveltekit-reload
				>
					Повторить
				</a>
			</div>
		</section>
	{:else if data.list.data.items.length === 0}
		<section class="panel stack">
			<h2>{data.search ? 'Ничего не найдено' : 'Произведений пока нет'}</h2>
			{#if data.search}<div>
					<a class="button secondary" href={resolve('/(public)/works')}>Сбросить поиск</a>
				</div>{/if}
		</section>
	{:else}
		<div class="cards">
			{#each data.list.data.items as work (work.id)}
				<a
					class="panel work-card stack"
					href={resolve('/(public)/works/[workId]', { workId: work.id })}
				>
					<span class="work-icon"><Icon icon={BookOpen01Icon} size={28} /></span>
					<div>
						<h2>{work.title}</h2>
						<span class="muted">{work.author}</span>
					</div>
					{#if work.description}<p class="work-description">{work.description}</p>{/if}
					<div class="work-footer row">
						<span class="muted"><DateLabel value={work.publishedAt} /></span><Icon
							icon={ArrowRight01Icon}
							size={18}
						/>
					</div>
				</a>
			{/each}
		</div>
	{/if}
	{#if data.list.isSuccess}<Pagination
			total={data.list.data.total}
			offset={data.offset}
			url={page.url}
		/>{/if}
</div>

<style>
	.work-card {
		align-content: start;
		grid-template-rows: auto auto 1fr auto;
	}

	.work-card:hover {
		border-color: var(--green);
	}

	.work-icon {
		display: grid;
		place-items: center;
		width: 50px;
		height: 50px;
		border-radius: 12px;
		background: var(--pale);
		color: var(--green);
	}

	.work-description {
		display: -webkit-box;
		-webkit-box-orient: vertical;
		-webkit-line-clamp: 3;
		line-clamp: 3;
		margin: 0;
		overflow: hidden;
	}

	.work-footer {
		justify-content: space-between;
		color: var(--green);
	}
</style>
