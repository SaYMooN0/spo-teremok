<script lang="ts">
	import RelativeTime from 'svelte-relative-time';
	let { value }: { value: string } = $props();
	const date = $derived(Date.parse(value));
	const full = $derived(
		new Intl.DateTimeFormat('ru-RU', { dateStyle: 'medium', timeZone: 'UTC' }).format(date)
	);
</script>

{#if Number.isFinite(date)}
	<time datetime={value} title={full}><RelativeTime {date} locale="ru" /></time>
{/if}
