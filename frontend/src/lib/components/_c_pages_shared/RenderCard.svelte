<script lang="ts">
	import { resolve } from '$app/paths';
	import { Download01Icon } from '@hugeicons/core-free-icons';
	import Icon from '../layout/Icon.svelte';
	import DateLabel from '../_c_shared/DateLabel.svelte';
	import StatusBadge from '../_c_shared/StatusBadge.svelte';
	import Feedback from '../_c_shared/Feedback.svelte';
	import type { Render } from '#lib/ts/work/contracts.ts';
	let {
		render,
		segmentTitles = {},
		title,
		showStatus = true
	}: {
		render: Render;
		segmentTitles?: Record<string, string>;
		title?: string;
		showStatus?: boolean;
	} = $props();
</script>

<article class="list-item stack">
	<div class="row">
		<h3>{title ?? render.displayName}</h3>
		{#if showStatus}<StatusBadge status={render.status} />{/if}
		<span class="badge">{render.format.toUpperCase()}</span>
		<span class="muted"><DateLabel value={render.completedAt ?? render.createdAt} /></span>
		{#if title}<span class="muted">{render.displayName}</span>{/if}
	</div>
	{#if render.errorCode}<Feedback errs={[{ code: render.errorCode }]} />{/if}
	{#each render.outputs as output (output.index)}
		<div class="stack">
			{#if render.splitBySegment}<strong>
					{(output.segmentId && segmentTitles[output.segmentId]) ||
						'Сцена ' + (output.index + 1)}
				</strong>{/if}
			<div class="row">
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
</article>
