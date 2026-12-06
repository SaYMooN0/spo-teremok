<script lang="ts">
	import { resolve } from '$app/paths';
	import { ArrowDown01Icon, Download01Icon, HeadphonesIcon } from '@hugeicons/core-free-icons';
	import Icon from '../layout/Icon.svelte';
	import DateLabel from '../_c_shared/DateLabel.svelte';
	import StatusBadge from '../_c_shared/StatusBadge.svelte';
	import Feedback from '../_c_shared/Feedback.svelte';
	import type { Render } from '#lib/ts/work/contracts.ts';

	interface Props {
		render: Render;
		segmentTitles?: Record<string, string>;
		title?: string;
		showStatus?: boolean;
		disclosure?: boolean;
	}

	let {
		render,
		segmentTitles = {},
		title,
		showStatus = true,
		disclosure = false
	}: Props = $props();
</script>

{#snippet metadata()}
	<div class="render-name">
		<span class="render-mark"><Icon icon={HeadphonesIcon} size={18} /></span>
		<div>
			<strong>{title ?? render.displayName}</strong>
			{#if title}<span class="muted">{render.displayName}</span>{/if}
		</div>
	</div>
	<span class="badge">{render.format.toUpperCase()}</span>
	<span class="muted"><DateLabel value={render.completedAt ?? render.createdAt} /></span>
	{#if showStatus}<StatusBadge status={render.status} />{/if}
{/snippet}

{#snippet outputs()}
	{#if render.errorCode}<Feedback errs={[{ code: render.errorCode }]} />{/if}
	{#each render.outputs as output (output.index)}
		<div class="output">
			{#if render.splitBySegment}<strong>
					{(output.segmentId && segmentTitles[output.segmentId]) ||
						'Сцена ' + (output.index + 1)}
				</strong>{/if}
			<div class="row output-controls">
				<audio controls preload="none" aria-label="Прослушать сборку" src={output.url}
				></audio>
				<a
					class="button secondary"
					href={resolve('/api/v1/[...path]?download=true', {
						path: 'renders/' + render.id + '/outputs/' + output.index
					})}
					download
				>
					<Icon icon={Download01Icon} size={18} /> Скачать
				</a>
			</div>
		</div>
	{/each}
	{#if disclosure}
		<a class="link" href={resolve('/(public)/works/[workId]', { workId: render.workId })}>
			Открыть произведение
		</a>
	{/if}
{/snippet}

{#if disclosure}
	<details class="render-detail">
		<summary class="render-header">
			{@render metadata()}
			<span class="render-chevron"><Icon icon={ArrowDown01Icon} size={16} /></span>
		</summary>
		<div class="stack render-files">{@render outputs()}</div>
	</details>
{:else}
	<article class="render-inline stack">
		<div class="row">{@render metadata()}</div>
		{@render outputs()}
	</article>
{/if}

<style>
	.render-detail {
		min-width: 0;
		border-bottom: 1px solid var(--line);
	}

	.render-detail:last-child {
		border-bottom: 0;
	}

	.render-header {
		display: grid;
		grid-template-columns:
			minmax(0, 2fr) minmax(3.5rem, 0.5fr) minmax(5.5rem, 1fr) minmax(6rem, 1fr)
			auto;
		align-items: center;
		gap: 0.875rem;
		padding: 0.875rem 1.125rem;
		list-style: none;
		cursor: pointer;
	}

	.render-header::-webkit-details-marker {
		display: none;
	}

	.render-header:hover,
	.render-detail[open] .render-header {
		background: #f5faf6;
	}

	.render-header:focus-visible {
		outline-offset: -3px;
	}

	.render-detail[open] .render-chevron {
		transform: rotate(180deg);
	}

	.render-chevron {
		display: flex;
		color: var(--muted);
	}

	.render-name {
		display: flex;
		align-items: center;
		gap: 0.75rem;
		min-width: 0;
		overflow-wrap: anywhere;
	}

	.render-name strong {
		display: block;
	}

	.render-name .muted,
	.render-header > .muted {
		font-size: 0.875rem;
	}

	.render-mark {
		display: grid;
		flex-shrink: 0;
		place-items: center;
		width: 2.5rem;
		height: 2.5rem;
		border-radius: 0.5rem;
		background: var(--pale);
		color: var(--green);
	}

	.render-inline {
		padding: 1rem 0 0;
		border-top: 1px solid var(--line);
	}

	.render-files {
		padding: 1.125rem;
	}

	.output {
		display: grid;
		gap: 0.625rem;
	}

	.output-controls audio {
		flex: 1 1 12rem;
		min-width: min(100%, 12rem);
	}

	@media (width <= 760px) {
		.render-header {
			grid-template-columns: minmax(0, 1fr) auto;
			gap: 0.625rem;
		}

		.render-name {
			grid-column: 1;
		}

		.render-chevron {
			grid-row: 1;
			grid-column: 2;
		}

		.render-header > .muted {
			grid-row: 2;
			grid-column: 2;
		}
	}
</style>
