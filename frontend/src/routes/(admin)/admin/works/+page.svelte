<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { Add01Icon, ArrowRight01Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import DateLabel from '#lib/components/_c_shared/DateLabel.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
	import StatusBadge from '#lib/components/_c_shared/StatusBadge.svelte';
	import WorkSearch from '#lib/components/_c_pages_shared/WorkSearch.svelte';
	import type { PageProps } from './$types';
	let { data }: PageProps = $props();
</script>

<svelte:head><title>Управление произведениями — Теремок</title></svelte:head>
<div class="page-heading">
	<h1>Произведения</h1>
	<a class="button" href={resolve('/(admin)/admin/works/new')}>
		<Icon icon={Add01Icon} size={18} /> Новое произведение
	</a>
</div>
<div class="stack">
	<section class="panel">
		<WorkSearch search={data.search} sort={data.sort} direction={data.direction} admin />
	</section>
	{#if !data.list.isSuccess}
		<section class="panel stack">
			<Feedback errs={data.list.errs} />
			<div>
				<button class="button secondary" type="button" onclick={() => invalidateAll()}>
					Повторить
				</button>
			</div>
		</section>
	{:else if !data.list.data.items.length}
		<section class="panel">
			<h2>{data.search ? 'Ничего не найдено' : 'Произведений пока нет'}</h2>
		</section>
	{:else}
		<ul class="panel list">
			{#each data.list.data.items as work (work.id)}
				<li class="list-item">
					<div>
						<a
							class="link"
							href={resolve('/(admin)/admin/works/[workId]', { workId: work.id })}
						>
							{work.title}
						</a>
						<p class="muted">{work.author} · <DateLabel value={work.updatedAt} /></p>
					</div>
					<div class="row">
						<StatusBadge
							status={work.status === 'Published' && !work.contentReady
								? 'Preparing'
								: work.status}
						/>
						<a
							class="icon-button"
							aria-label={'Открыть «' + work.title + '»'}
							href={resolve('/(admin)/admin/works/[workId]', { workId: work.id })}
						>
							<Icon icon={ArrowRight01Icon} size={18} />
						</a>
					</div>
				</li>
			{/each}
		</ul>
	{/if}
	{#if data.list.isSuccess}<Pagination
			total={data.list.data.total}
			offset={data.offset}
			url={new URL(page.url.href)}
		/>{/if}
</div>
