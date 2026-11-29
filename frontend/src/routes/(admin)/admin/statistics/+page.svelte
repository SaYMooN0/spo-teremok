<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import { ReloadIcon } from '@hugeicons/core-free-icons';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import type { Statistics } from '#lib/ts/work/contracts.ts';
	import type { PageProps } from './$types';
	let { data }: PageProps = $props();
	let busy = $state(false);
	const metrics: [keyof Omit<Statistics, 'partial' | 'unavailable'>, string][] = [
		['users', 'Пользователи'],
		['publishedWorks', 'Опубликованные произведения'],
		['takes', 'Дубли'],
		['publishedRoles', 'Опубликованные озвучки ролей'],
		['renders', 'Сборки'],
		['queued', 'В очереди'],
		['running', 'Обрабатываются'],
		['failed', 'Завершились с ошибкой']
	];
	const number = new Intl.NumberFormat('ru-RU');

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
	{#if statistics.partial}<p class="notice" role="status">Часть данных сейчас недоступна.</p>{/if}
	<div class="cards">
		{#each metrics as [key, label] (key)}
			<section class="panel stack">
				<h2>{label}</h2>
				<span class="value">
					{statistics[key] === null ? 'Недоступно' : number.format(statistics[key])}
				</span>
			</section>
		{/each}
	</div>
{:else}
	<section class="panel"><Feedback errs={data.statistics.errs} /></section>
{/if}

<style>
	.value {
		color: var(--green);
		font-size: 1.5rem;
		font-weight: 600;
	}
</style>
