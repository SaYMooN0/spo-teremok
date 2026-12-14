<script lang="ts">
	import { Tick02Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import { stageDirection } from '#lib/components/_c_shared/ScriptLine.svelte';
	import type { StudioPageState } from '../studio-page-state.svelte';

	interface Props {
		state: StudioPageState;
	}

	let { state: studio }: Props = $props();
	const previews = $derived(
		studio.lines.map((line) =>
			line.text.replace(stageDirection, ' ').replace(/\s+/g, ' ').trim()
		)
	);
	let list = $state<HTMLOListElement>();

	$effect(() => {
		const item = list?.children[studio.lineIndex];
		if (!item || !list?.clientHeight) return;
		const top = item.getBoundingClientRect().top - list.getBoundingClientRect().top;
		if (top < 0 || top + item.clientHeight > list.clientHeight)
			list.scrollTop += top - (list.clientHeight - item.clientHeight) / 2;
	});
</script>

<section class="panel fragments" aria-labelledby="fragments-heading">
	<div class="fragment-heading">
		<h2 id="fragments-heading">Реплики</h2>
		<span class="muted">{studio.lines.length}</span>
	</div>
	{#if studio.lines.length}
		<div class="field fragment-select">
			<label for="studio-fragment">Реплика</label>
			<select
				id="studio-fragment"
				value={studio.fragmentId}
				disabled={studio.mode !== 'idle'}
				onchange={(event) => {
					studio.selectFragment(event.currentTarget.value);
					event.currentTarget.value = studio.fragmentId;
				}}
			>
				{#each studio.lines as line, index (line.id)}
					<option value={line.id}>
						{studio.picked[line.id] ? '✓ ' : ''}{index + 1}. {line.segment} · {previews[
							index
						].slice(0, 66)}{previews[index].length > 66 ? '…' : ''}
					</option>
				{/each}
			</select>
		</div>
		<ol class="fragment-list" bind:this={list}>
			{#each studio.lines as line, index (line.id)}
				<li>
					<button
						type="button"
						aria-pressed={line.id === studio.fragmentId}
						disabled={studio.mode !== 'idle'}
						onclick={() => studio.selectFragment(line.id)}
					>
						<span class="fragment-number">{index + 1}</span>
						<span class="fragment-description">
							<span class="fragment-text">{previews[index]}</span>
							<span class="fragment-segment">{line.segment}</span>
						</span>
						{#if studio.picked[line.id]}
							<span class="selected">
								<Icon icon={Tick02Icon} size={16} /><span class="sr-only">
									Дубль выбран
								</span>
							</span>
						{/if}
					</button>
				</li>
			{/each}
		</ol>
	{:else}
		<p class="muted fragment-select">У этой роли нет реплик.</p>
	{/if}
</section>

<style>
	.fragments {
		padding: 0;
		overflow: hidden;
	}

	.fragment-heading {
		display: flex;
		justify-content: space-between;
		align-items: center;
		gap: 0.75rem;
		padding: 1.25rem 1.375rem;
	}

	.fragment-select {
		padding: 0 1.375rem 1.25rem;
	}

	.fragment-list {
		display: grid;
		max-height: 43rem;
		padding: 0;
		margin: 0;
		overflow: auto;
		list-style: none;
	}

	button {
		display: flex;
		align-items: start;
		gap: 0.75rem;
		width: 100%;
		padding: 1rem 1.125rem;
		border-top: 1px solid var(--line);
		color: #526459;
		text-align: left;
	}

	button:focus-visible {
		outline-offset: -3px;
	}

	button:hover:not(:disabled),
	button[aria-pressed='true'] {
		background: var(--pale);
		color: var(--green-hover);
	}

	.fragment-number,
	.fragment-segment {
		color: var(--muted);
		font-size: 0.8125rem;
	}

	.fragment-number {
		margin-top: 0.125rem;
		font-variant-numeric: tabular-nums;
	}

	.fragment-description {
		display: grid;
		flex: 1;
		gap: 0.375rem;
		min-width: 0;
	}

	.fragment-text {
		display: -webkit-box;
		overflow: hidden;
		font-size: 0.9375rem;
		line-height: 1.5;
		overflow-wrap: anywhere;
		-webkit-box-orient: vertical;
		-webkit-line-clamp: 2;
		line-clamp: 2;
	}

	.selected {
		color: var(--green);
	}

	@media (width > 975px) {
		div.fragment-select {
			display: none;
		}
	}

	@media (width <= 975px) {
		.fragment-list {
			display: none;
		}
	}
</style>
