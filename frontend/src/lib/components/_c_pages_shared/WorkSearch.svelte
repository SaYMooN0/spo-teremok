<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { navigating } from '$app/state';
	import { ArrowDown01Icon, Search01Icon } from '@hugeicons/core-free-icons';
	import Icon from '../layout/Icon.svelte';

	interface Props {
		search: string;
		sort: string;
		direction: string;
		total?: number;
		admin?: boolean;
	}

	let { search, sort, direction, total, admin = false }: Props = $props();
	const action = $derived(admin ? resolve('/(admin)/admin/works') : resolve('/(public)/works'));
	const updating = $derived(navigating.to?.url.pathname === action);

	function submit(event: SubmitEvent) {
		event.preventDefault();
		const form = event.currentTarget as HTMLFormElement;
		const fields = new FormData(form);
		const query = new URLSearchParams({
			search: String(fields.get('search') ?? '').trim(),
			sort: String(fields.get('sort') ?? sort),
			direction: String(
				event.submitter === directionButton ? directionButton.value : direction
			)
		});
		const path = admin
			? resolve(`/(admin)/admin/works?${query}`)
			: resolve(`/(public)/works?${query}`);
		void goto(path, { reset: false });
	}

	let directionButton: HTMLButtonElement;
</script>

<form class="work-search" {action} method="get" onsubmit={submit}>
	<div class="search-line">
		<label class="search-field">
			<span class="sr-only">Поиск</span>
			<span class="search-icon"><Icon icon={Search01Icon} size={18} /></span>
			<input
				type="search"
				name="search"
				value={search}
				maxlength="200"
				placeholder="Название или автор"
			/>
		</label>
		<button class="button secondary" type="submit" name="direction" value={direction}>
			Найти
		</button>
	</div>
	<div class="search-meta">
		{#if total !== undefined}<span aria-live="polite">
				Найдено: {total.toLocaleString('ru-RU')}
			</span>{/if}
		<div class="sort-controls">
			<label for="work-sort">Сортировка</label>
			<select
				id="work-sort"
				name="sort"
				value={sort}
				onchange={(event) => event.currentTarget.form?.requestSubmit()}
			>
				<option value={admin ? 'updatedAt' : 'publishedAt'}>
					{admin ? 'По обновлению' : 'По дате публикации'}
				</option>
				<option value="title">По названию</option>
				<option value="author">По автору</option>
			</select>
			<button
				class="icon-button direction"
				class:ascending={direction === 'asc'}
				type="submit"
				name="direction"
				aria-label={direction === 'asc'
					? 'По возрастанию. Сменить порядок'
					: 'По убыванию. Сменить порядок'}
				title={direction === 'asc' ? 'По возрастанию' : 'По убыванию'}
				value={direction === 'asc' ? 'desc' : 'asc'}
				bind:this={directionButton}
			>
				<Icon icon={ArrowDown01Icon} size={16} />
			</button>
		</div>
	</div>
	{#if updating}<span class="sr-only" role="status">Обновляем каталог…</span>{/if}
</form>

<style>
	.work-search {
		display: grid;
		gap: 1.5rem;
	}

	.search-line,
	.search-meta,
	.sort-controls {
		display: flex;
		align-items: center;
		gap: 0.75rem;
	}

	.search-field {
		position: relative;
		display: flex;
		flex: 1;
		align-items: center;
		min-width: 0;
		color: var(--muted);
	}

	.search-icon {
		position: absolute;
		left: 0.875rem;
		pointer-events: none;
	}

	.search-field input {
		width: 100%;
		padding-left: 2.625rem;
		font-size: 0.9375rem;
	}

	.search-meta {
		flex-wrap: wrap;
		justify-content: space-between;
		color: var(--muted);
		font-size: 0.875rem;
		font-variant-numeric: tabular-nums;
	}

	.sort-controls {
		flex-wrap: wrap;
		gap: 0.5rem;
		margin-left: auto;
	}

	.sort-controls select {
		min-height: 2.25rem;
		padding-left: 0.375rem;
		border-color: transparent;
		background-color: transparent;
		color: #46594c;
	}

	.direction {
		width: 2.25rem;
		min-height: 2.25rem;
	}

	.ascending {
		transform: rotate(180deg);
	}

	@media (width <= 500px) {
		.sort-controls {
			margin-left: 0;
		}
	}
</style>
