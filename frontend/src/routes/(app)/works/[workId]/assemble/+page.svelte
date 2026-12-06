<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import AssemblePage from './_c_page/AssemblePage.svelte';
	import type { PageProps } from './$types';
	let { data }: PageProps = $props();
</script>

<svelte:head><title>Собрать озвучку — Теремок</title></svelte:head>
{#if data.work.isSuccess && data.content.isSuccess}
	{#key data.workId}
		<AssemblePage
			workId={data.workId}
			work={data.work.data}
			content={data.content.data}
			publications={data.publications}
		/>
	{/key}
{:else}
	<section class="panel stack">
		<h1>Собрать озвучку</h1>
		<Feedback
			errs={!data.work.isSuccess
				? data.work.errs
				: !data.content.isSuccess
					? data.content.errs
					: []}
		/>
		<div>
			<button class="button secondary" type="button" onclick={() => invalidateAll()}>
				Повторить
			</button>
		</div>
	</section>
{/if}
