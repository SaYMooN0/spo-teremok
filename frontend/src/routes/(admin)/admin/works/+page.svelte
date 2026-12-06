<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { Add01Icon, BookOpen01Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import DateLabel from '#lib/components/_c_shared/DateLabel.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
	import StatusBadge from '#lib/components/_c_shared/StatusBadge.svelte';
	import WorkSearch from '#lib/components/_c_pages_shared/WorkSearch.svelte';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
	let reloading = $state(false);

	async function reload() {
		reloading = true;
		try {
			await invalidateAll();
		} finally {
			reloading = false;
		}
	}
</script>

<svelte:head><title>Управление произведениями — Теремок</title></svelte:head>
<div class="page-heading">
	<h1>Произведения</h1>
	<a class="button" href={resolve('/(admin)/admin/works/new')}>
		<Icon icon={Add01Icon} size={18} /> Новое произведение
	</a>
</div>
<div class="stack">
	<WorkSearch
		search={data.search}
		sort={data.sort}
		direction={data.direction}
		total={data.list.isSuccess ? data.list.data.total : undefined}
		admin
	/>
	{#if !data.list.isSuccess}
		<section class="panel stack">
			<Feedback errs={data.list.errs} />
			<div>
				<button
					class="button secondary"
					type="button"
					onclick={reload}
					disabled={reloading}
				>
					{reloading ? 'Обновляем…' : 'Повторить'}
				</button>
			</div>
		</section>
	{:else if !data.list.data.items.length}
		<section class="panel empty">
			<Icon icon={BookOpen01Icon} size={34} />
			<h2>{data.search ? 'Ничего не найдено' : 'Произведений пока нет'}</h2>
			{#if data.search}<a class="button secondary" href={resolve('/(admin)/admin/works')}>
					Сбросить поиск
				</a>{/if}
		</section>
	{:else}
		<section class="panel work-table" aria-label="Список произведений">
			<div class="table-row table-labels" aria-hidden="true">
				<span>Произведение</span><span>Обновлено</span><span>Статус</span>
			</div>
			<ul>
				{#each data.list.data.items as work (work.id)}
					<li>
						<a
							class="table-row"
							href={resolve('/(admin)/admin/works/[workId]', { workId: work.id })}
						>
							<span class="work-info">
								<span class="work-mark">
									<Icon icon={BookOpen01Icon} size={18} />
								</span>
								<span>
									<strong>{work.title}</strong><span class="muted">
										{work.author}
									</span>
								</span>
							</span>
							<span class="muted"><DateLabel value={work.updatedAt} /></span>
							<StatusBadge
								status={work.status === 'Published' && !work.contentReady
									? 'Preparing'
									: work.status}
							/>
						</a>
					</li>
				{/each}
			</ul>
		</section>
		<Pagination total={data.list.data.total} offset={data.offset} url={page.url} />
	{/if}
</div>

<style>
	.work-table {
		padding: 0;
		overflow: hidden;
	}

	ul {
		padding: 0;
		margin: 0;
		list-style: none;
	}

	.table-row {
		display: grid;
		grid-template-columns: minmax(0, 2.5fr) minmax(7.5rem, 1fr) minmax(8rem, 1fr);
		align-items: center;
		gap: 0.875rem;
		padding: 0.875rem 1.125rem;
		border-bottom: 1px solid var(--line);
	}

	li:last-child .table-row {
		border-bottom: 0;
	}

	a.table-row:hover {
		background: #f5faf6;
	}

	a.table-row:focus-visible {
		outline-offset: -3px;
	}

	.table-labels {
		background: #fafbf9;
		color: var(--muted);
		font-size: 0.875rem;
		font-weight: 600;
	}

	.work-info {
		display: flex;
		align-items: center;
		gap: 0.75rem;
		min-width: 0;
		overflow-wrap: anywhere;
	}

	.work-info strong {
		display: block;
	}

	.work-info .muted,
	.table-row > .muted {
		font-size: 0.875rem;
	}

	.work-mark {
		display: grid;
		flex-shrink: 0;
		place-items: center;
		width: 2.5rem;
		height: 2.5rem;
		border-radius: 0.5rem;
		background: var(--pale);
		color: var(--green);
	}

	.empty {
		display: grid;
		justify-items: center;
		gap: 1rem;
		padding-block: 3.25rem;
		color: var(--muted);
		text-align: center;
	}

	.empty h2 {
		color: #33483a;
	}

	@media (width <= 540px) {
		.table-row {
			grid-template-columns: minmax(0, 1fr) auto;
			gap: 0.625rem;
		}

		.table-labels {
			display: none;
		}

		.work-info {
			grid-column: 1 / -1;
		}
	}
</style>
