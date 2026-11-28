<script lang="ts">
	let { title, description }: { title: string; description: string } = $props();
</script>

<svelte:head><title>{title} — Теремок</title></svelte:head>
<section class="panel">
	<h1>{title}</h1>
	<p>{description}</p>
	<p class="muted">Каркас страницы. Реализовать по PROMPT.md.</p>
</section>
