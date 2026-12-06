<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import { ReloadIcon } from '@hugeicons/core-free-icons';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import type { Statistics } from '#lib/ts/work/contracts.ts';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
	let busy = $state(false);
	type Metric = [keyof Omit<Statistics, 'partial' | 'unavailable'>, string];
	const libraryMetrics: Metric[] = [
		['publishedWorks', 'Опубликованные произведения'],
		['users', 'Пользователи'],
		['takes', 'Дубли'],
		['publishedRoles', 'Опубликованные озвучки ролей']
	];
	const renderMetrics: Metric[] = [
		['renders', 'Всего сборок'],
		['queued', 'В очереди'],
		['running', 'Обрабатываются'],
		['failed', 'Завершились с ошибкой']
	];
	const number = new Intl.NumberFormat('ru-RU');
	const format = (value: number | null) => (value === null ? 'Недоступно' : number.format(value));

	async function reload() {
		busy = true;
		try {
			await invalidateAll();
		} finally {
			busy = false;
		}
	}
</script>

<svelte:head><title>Статистика — Теремок</title></svelte:head>
<div class="page-heading">
	<h1>Статистика</h1>
	<button type="button" class="button secondary" onclick={reload} disabled={busy}>
		<Icon icon={ReloadIcon} size={18} />
		{busy ? 'Обновляем…' : 'Обновить'}
	</button>
</div>
{#if data.statistics.isSuccess}
	{@const statistics = data.statistics.data}
	<div class="stack statistics" aria-busy={busy}>
		{#if statistics.partial}<p class="notice" role="status">
				Часть данных сейчас недоступна.
			</p>{/if}
		<dl class="overview">
			{#each libraryMetrics as [key, label] (key)}
				<div class="panel">
					<dt>{label}</dt>
					<dd class:missing={statistics[key] === null}>{format(statistics[key])}</dd>
				</div>
			{/each}
		</dl>
		<section class="panel stack" aria-labelledby="renders-metrics">
			<h2 id="renders-metrics">Сборки</h2>
			<dl class="render-metrics">
				{#each renderMetrics as [key, label] (key)}
					<div>
						<dt>{label}</dt>
						<dd class:missing={statistics[key] === null}>{format(statistics[key])}</dd>
					</div>
				{/each}
			</dl>
		</section>
	</div>
{:else}
	<section class="panel"><Feedback errs={data.statistics.errs} /></section>
{/if}

<style>
	.statistics {
		gap: 1.5rem;
	}

	.overview,
	.render-metrics {
		display: grid;
		grid-template-columns: repeat(4, minmax(0, 1fr));
		gap: 1.125rem;
		margin: 0;
	}

	dt {
		color: var(--muted);
		font-size: 0.875rem;
		line-height: 1.5;
		overflow-wrap: anywhere;
	}

	dd {
		margin: 0.875rem 0 0;
		color: #547c5d;
		font-size: 2rem;
		font-weight: 600;
		font-variant-numeric: tabular-nums;
		overflow-wrap: anywhere;
	}

	.render-metrics {
		padding-top: 1.125rem;
		border-top: 1px solid var(--line);
	}

	.render-metrics dd {
		font-size: 1.625rem;
	}

	dd.missing {
		color: var(--muted);
		font-size: 0.875rem;
	}

	@media (width <= 1050px) {
		.overview,
		.render-metrics {
			grid-template-columns: repeat(2, minmax(0, 1fr));
		}
	}
</style>
