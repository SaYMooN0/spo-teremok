<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import WorkEditor from '../_c_pages_shared/WorkEditor.svelte';
	import type { PageProps } from './$types';
	let { data }: PageProps = $props();
</script>

<svelte:head>
	<title>{data.work.isSuccess ? data.work.data.title : 'Произведение'} — Теремок</title>
</svelte:head>
{#if data.work.isSuccess}
	{#key data.work.data.id + data.work.data.updatedAt + data.work.data.contentReady}<WorkEditor
			work={data.work.data}
		/>{/key}
{:else}
	<div class="panel stack">
		<h1>Произведение</h1>
		<Feedback errs={data.work.errs} />
		<div>
			<button class="button secondary" type="button" onclick={() => invalidateAll()}>
				Повторить
			</button>
		</div>
	</div>
{/if}
