<script lang="ts">
	import { audioFormats, type AudioFormat } from '#lib/ts/media/recording-duration.ts';
	let {
		value = $bindable('mp3'),
		disabled = false
	}: { value?: AudioFormat; disabled?: boolean } = $props();
</script>

<select bind:value {disabled}>
	{#each audioFormats as format (format)}<option value={format}>
			{format.toUpperCase()}
		</option>{/each}
</select>
