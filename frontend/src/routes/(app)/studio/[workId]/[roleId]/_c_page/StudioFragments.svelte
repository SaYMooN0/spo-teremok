<script lang="ts">
	import { tick } from 'svelte';
	import {
		ArrowLeft01Icon,
		ArrowRight01Icon,
		Search01Icon,
		Tick02Icon
	} from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import { stageDirection } from '#lib/components/_c_shared/ScriptLine.svelte';
	import type { StudioPageState } from '../studio-page-state.svelte';

	let { state: studio }: { state: StudioPageState } = $props();
	let query = $state('');
	let search = $state<HTMLInputElement>();
	let list = $state<HTMLOListElement>();
	let listHeight = $state(0);
	let listWidth = $state(0);
	const term = $derived(query.trim().toLocaleLowerCase('ru').replace(/^№\s*/, ''));
	const recorded = $derived(new Set(studio.recordedFragments));
	const lines = $derived(
		studio.lines.map((line, index) => ({
			...line,
			number: index + 1,
			preview: line.text.replace(stageDirection, ' ').replace(/\s+/g, ' ').trim(),
			searchText: (line.text + ' ' + line.segment).toLocaleLowerCase('ru')
		}))
	);
	const matches = $derived(
		lines.filter((line) => {
			if (
				studio.onlyUnvoiced &&
				studio.picked[line.id] &&
				line.id !== studio.retainedFragment
			)
				return false;
			return !term || String(line.number) === term || line.searchText.includes(term);
		})
	);
	$effect(() => {
		const index = matches.findIndex((line) => line.id === studio.fragmentId);
		const item = list?.children[index];
		if (!item || !list || !listHeight || !listWidth) return;
		const bounds = item.getBoundingClientRect();
		const container = list.getBoundingClientRect();
		const top = bounds.top - container.top;
		const left = bounds.left - container.left;
		if (top < 0 || top + bounds.height > listHeight)
			list.scrollTop += top - (listHeight - bounds.height) / 2;
		if (left < 0 || left + bounds.width > listWidth)
			list.scrollLeft += left - (listWidth - bounds.width) / 2;
	});

	async function openSearch() {
		studio.collapsed = false;
		await tick();
		search?.focus();
	}
</script>

<section class="panel fragments" class:collapsed={studio.collapsed} aria-label="Реплики">
	<div class="tools">
		<div class="fragment-heading">
			{#if !studio.collapsed}
				<h2><span>Реплики</span> <span class="badge">{matches.length}</span></h2>
			{/if}
			<button
				type="button"
				class="toggle"
				aria-label={studio.collapsed ? 'Развернуть реплики' : 'Свернуть реплики'}
				aria-expanded={!studio.collapsed}
				title={studio.collapsed ? 'Развернуть реплики' : 'Свернуть реплики'}
				onclick={() => (studio.collapsed = !studio.collapsed)}
			>
				<Icon icon={studio.collapsed ? ArrowLeft01Icon : ArrowRight01Icon} size={18} />
			</button>
		</div>
		{#if studio.collapsed}
			<button
				type="button"
				class="toggle"
				class:filtered={!!term}
				title="Поиск и фильтры"
				aria-label="Поиск и фильтры"
				onclick={openSearch}
			>
				<Icon icon={Search01Icon} size={17} />
			</button>
		{:else}
			<label class="search">
				<Icon icon={Search01Icon} size={17} />
				<input
					type="search"
					placeholder="Поиск по репликам"
					aria-label="Поиск по тексту, номеру и сегменту"
					bind:value={query}
					bind:this={search}
				/>
			</label>
		{/if}
		<label class="check-label" title={studio.collapsed ? 'Только неозвученные' : undefined}>
			<input
				type="checkbox"
				checked={studio.onlyUnvoiced}
				onchange={(event) => studio.setUnvoiced(event.currentTarget.checked)}
			/>
			<span class:sr-only={studio.collapsed}>Только неозвученные</span>
		</label>
	</div>
	<ol
		class="fragment-list"
		bind:this={list}
		bind:clientHeight={listHeight}
		bind:clientWidth={listWidth}
	>
		{#each matches as line (line.id)}
			{@const selected = !!studio.picked[line.id]}
			{@const status = selected
				? 'Дубль выбран'
				: recorded.has(line.id)
					? 'Есть дубли без выбора'
					: 'Нет дублей'}
			<li>
				<button
					type="button"
					class="line"
					aria-pressed={line.id === studio.fragmentId}
					disabled={studio.mode !== 'idle' || !!studio.busyTakeId}
					title={studio.collapsed
						? line.preview + ' · ' + line.segment + ' · ' + status
						: status}
					aria-label={'Реплика ' +
						line.number +
						'. ' +
						line.text +
						'. ' +
						line.segment +
						'. ' +
						status}
					onclick={() => studio.selectFragment(line.id)}
				>
					<span class="fragment-number">{line.number}</span>
					{#if !studio.collapsed}
						<span class="description">
							<span class="text">{line.preview}</span>
							<span class="segment">{line.segment}</span>
						</span>
					{/if}
					{#if selected}
						<span class="indicator">
							<Icon icon={Tick02Icon} size={15} strokeWidth={2.5} />
						</span>
					{:else if recorded.has(line.id)}
						<span class="indicator dot"></span>
					{/if}
				</button>
			</li>
		{:else}
			<li class="empty muted" title="Нет совпадений">
				{studio.collapsed
					? '—'
					: term
						? 'Совпадений нет'
						: studio.onlyUnvoiced
							? 'Для всех реплик выбраны дубли'
							: 'У этой роли нет реплик'}
			</li>
		{/each}
	</ol>
</section>

<style>
	.fragments {
		display: flex;
		flex-direction: column;
		min-height: 0;
		padding: 0;
		overflow: hidden;
	}

	.tools {
		display: grid;
		flex: none;
		grid-template-rows: 2.25rem calc(2.5rem + 2px) 1.75rem;
		align-items: center;
		gap: 0.625rem;
		padding: 0.875rem 1rem;
		border-bottom: 1px solid var(--line);
	}

	.fragment-heading {
		display: flex;
		justify-content: space-between;
		align-items: center;
		gap: 0.5rem;
	}

	h2 {
		display: inline-flex;
		flex: none;
		align-items: center;
		gap: 0.5rem;
		overflow-wrap: normal;
		white-space: nowrap;
	}

	.toggle {
		display: grid;
		flex: none;
		place-items: center;
		width: 2.25rem;
		height: 2.25rem;
		padding: 0;
		border-radius: 0.5rem;
		color: #526459;
	}

	.toggle:hover,
	.filtered {
		background: var(--pale);
		color: var(--green-hover);
	}

	.search {
		display: flex;
		align-items: center;
		gap: 0.5rem;
		min-width: 0;
		padding-inline: 0.75rem;
		border: 1px solid #dce2df;
		border-radius: 0.625rem;
		color: var(--muted);
	}

	.search:focus-within {
		border-color: var(--green);
		box-shadow: 0 0 0 1px var(--green);
	}

	.search input {
		width: 100%;
		min-height: 2.5rem;
		padding: 0;
		border: 0;
		outline: none;
		font-size: 0.9375rem;
	}

	.check-label {
		min-height: 1.75rem;
		font-size: 0.9375rem;
		white-space: nowrap;
		cursor: pointer;
	}

	.check-label input {
		margin: 0;
	}

	.fragment-list {
		flex: 1;
		padding: 0;
		margin: 0;
		overflow: auto;
		overscroll-behavior: contain;
		list-style: none;
		scrollbar-width: thin;
	}

	.line {
		position: relative;
		display: flex;
		align-items: center;
		gap: 0.75rem;
		width: 100%;
		height: 5.5rem;
		padding: 0 1rem;
		border-bottom: 1px solid var(--line);
		color: #48574e;
		text-align: left;
	}

	.line:focus-visible {
		outline-offset: -3px;
	}

	.line:hover:not(:disabled) {
		background: #f7f9f7;
	}

	.line[aria-pressed='true'] {
		background: var(--pale);
		color: var(--green-hover);
		box-shadow: inset 3px 0 var(--green);
	}

	.fragment-number {
		display: grid;
		place-items: center;
		min-width: 1.75rem;
		height: 1.75rem;
		padding-inline: 0.25rem;
		border-radius: 0.5rem;
		background: #f0f3f1;
		color: var(--muted);
		font-size: 0.875rem;
		font-weight: 600;
		font-variant-numeric: tabular-nums;
	}

	.line[aria-pressed='true'] .fragment-number {
		background: var(--green);
		color: white;
	}

	.description {
		display: grid;
		flex: 1;
		gap: 0.375rem;
		min-width: 0;
		overflow-wrap: anywhere;
	}

	.text {
		display: -webkit-box;
		overflow: hidden;
		font-size: 0.9375rem;
		line-height: 1.5;
		-webkit-box-orient: vertical;
		-webkit-line-clamp: 2;
		line-clamp: 2;
	}

	.segment {
		overflow: hidden;
		color: var(--muted);
		font-size: 0.8125rem;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	.indicator {
		display: grid;
		place-items: center;
		width: 1rem;
		height: 1rem;
		color: var(--green);
	}

	.dot::before {
		width: 7px;
		height: 7px;
		border-radius: 50%;
		background: #929c98;
		content: '';
	}

	.empty {
		padding: 1rem;
		text-align: center;
	}

	.collapsed .tools {
		justify-items: center;
		padding-inline: 0;
	}

	.collapsed .line {
		justify-content: center;
		padding-inline: 0;
	}

	.collapsed .indicator {
		position: absolute;
		top: 0.375rem;
		right: 0.125rem;
	}

	@media (width <= 990px), (height <= 620px) {
		.fragments {
			order: -1;
			max-height: 22rem;
		}

		.fragments.collapsed {
			flex-direction: row;
			align-items: center;
		}

		.collapsed .tools {
			display: flex;
			gap: 0.25rem;
			padding: 0.5rem;
			border-bottom: 0;
		}

		.collapsed .fragment-list {
			display: flex;
			overflow-x: auto;
		}

		.collapsed .line {
			width: 3rem;
			height: 3rem;
		}
	}
</style>
