<script module lang="ts">
	export const stageDirection = /(\[[^[\]]*\])/g;
</script>

<script lang="ts">
	let { text }: { text: string } = $props();
</script>

{#each text.split(stageDirection) as part, index (index)}
	{#if index % 2}<em>({part.slice(1, -1)})</em>{:else}{part}{/if}
{/each}

<style>
	em {
		color: var(--muted);
		font-size: 0.85em;
	}
</style>
