<script lang="ts">
	import { navigating, page } from '$app/state';
	import { resolve } from '$app/paths';
	import { BookOpen01Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import BookCover from '#lib/components/_c_pages_shared/BookCover.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
	import WorkSearch from '#lib/components/_c_pages_shared/WorkSearch.svelte';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
	const updating = $derived(navigating.to?.route.id === '/(public)/works');
	const catalogue = $derived(page.url.search ? encodeURIComponent(page.url.search.slice(1)) : '');
</script>

<svelte:head><title>Библиотека — Теремок</title></svelte:head>
<div class="page-heading"><h1>Библиотека</h1></div>
<div class="catalog-tab"><Icon icon={BookOpen01Icon} size={18} /> Все произведения</div>
<div class="catalog-search">
	<WorkSearch
		search={data.search}
		sort={data.sort}
		direction={data.direction}
		total={data.list.isSuccess ? data.list.data.total : undefined}
	/>
</div>
<section class="catalog-results" aria-label="Произведения" aria-busy={updating}>
	{#if !data.list.isSuccess}
		<div class="panel stack">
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
		</div>
	{:else if !data.list.data.items.length}
		<div class="empty">
			<Icon icon={BookOpen01Icon} size={34} />
			<h2>{data.search ? 'Ничего не найдено' : 'Произведений пока нет'}</h2>
			{#if data.search}<a class="button secondary" href={resolve('/(public)/works')}>
					Сбросить поиск
				</a>{/if}
		</div>
	{:else}
		<div class="book-grid">
			{#each data.list.data.items as work (work.id)}
				<a
					class="book-card"
					href={catalogue
						? resolve(`/(public)/works/[workId]?catalog=${catalogue}`, {
								workId: work.id
							})
						: resolve('/(public)/works/[workId]', { workId: work.id })}
				>
					<div class="cover-link">
						<BookCover title={work.title} author={work.author} />
					</div>
					<div class="book-description">
						<h2 title={work.title}>{work.title}</h2>
						<span title={work.author}>{work.author}</span>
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
</section>

<style>
	.catalog-tab {
		display: flex;
		align-items: center;
		gap: 0.625rem;
		width: fit-content;
		min-height: 3.125rem;
		margin-bottom: 0;
		border-bottom: 2px solid var(--green);
		color: var(--green-hover);
		font-size: 0.875rem;
		font-weight: 600;
	}

	.catalog-search {
		padding-top: 1.75rem;
		border-top: 1px solid #dfe5e1;
	}

	.catalog-results {
		display: grid;
		gap: 1.75rem;
		margin-top: 1.25rem;
	}

	.book-grid {
		display: grid;
		grid-template-columns: repeat(auto-fill, minmax(min(100%, 12.5rem), 1fr));
		gap: 2rem 1.75rem;
	}

	.book-card {
		min-width: 0;
		border-radius: 0.5rem;
	}

	.cover-link {
		transition: transform 150ms;
	}

	.book-card:hover .cover-link {
		transform: translateY(-3px);
	}

	.book-description {
		padding: 0.875rem 0 0;
	}

	.book-description h2,
	.book-description span {
		display: block;
		overflow: hidden;
		line-height: 1.5;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	.book-description h2 {
		font-size: 0.9375rem;
		font-weight: 600;
		letter-spacing: 0;
	}

	.book-card:hover h2 {
		color: var(--green);
	}

	.book-description span {
		margin-top: 0.25rem;
		color: var(--muted);
		font-size: 0.875rem;
	}

	.empty {
		display: grid;
		justify-items: center;
		gap: 1rem;
		padding: 3.25rem 1.25rem;
		border: 1px dashed #d6e0d8;
		border-radius: 0.875rem;
		background: #fafcfb;
		color: var(--muted);
		text-align: center;
	}

	.empty h2 {
		color: #33483a;
	}

	@media (width <= 1200px) {
		.book-grid {
			grid-template-columns: repeat(4, minmax(0, 1fr));
		}
	}

	@media (width <= 970px) {
		.book-grid {
			grid-template-columns: repeat(3, minmax(0, 1fr));
		}
	}

	@media (width <= 530px) {
		.book-grid {
			grid-template-columns: repeat(2, minmax(0, 1fr));
			gap: 1.5rem 1rem;
		}
	}
</style>
