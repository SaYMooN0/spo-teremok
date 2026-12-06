<script lang="ts">
	import { Tick02Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import type { StudioPageState } from '../studio-page-state.svelte';

	interface Props {
		state: StudioPageState;
	}

	let { state }: Props = $props();
</script>

<section class="panel fragments" aria-labelledby="fragments-heading">
	<div class="fragment-heading">
		<h2 id="fragments-heading">Реплики</h2>
		<span class="muted">{state.lines.length}</span>
	</div>
	{#if state.lines.length}
		<div class="field fragment-select">
			<label for="studio-fragment">Реплика</label>
			<select
				id="studio-fragment"
				value={state.fragmentId}
				disabled={state.mode !== 'idle'}
				onchange={(event) => state.selectFragment(event.currentTarget.value)}
			>
				{#each state.lines as line, index (line.id)}
					<option value={line.id}>
						{index + 1}. {line.segment} · {line.text.slice(0, 66)}{line.text.length > 66
							? '…'
							: ''}
					</option>
				{/each}
			</select>
		</div>
		<ol class="fragment-list">
			{#each state.lines as line, index (line.id)}
				<li>
					<button
						type="button"
						aria-pressed={line.id === state.fragmentId}
						disabled={state.mode !== 'idle'}
						onclick={() => state.selectFragment(line.id)}
					>
						<span class="fragment-number">{index + 1}</span>
						<span class="fragment-description">
							<span class="fragment-text">{line.text}</span>
							<span class="fragment-segment">{line.segment}</span>
						</span>
						{#if state.picked[line.id]}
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
