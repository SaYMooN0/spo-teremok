<script lang="ts">
	import { resolve } from '$app/paths';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import type { PageProps } from './$types';
	import StudioPage from './_c_page/StudioPage.svelte';
	let { data }: PageProps = $props();
</script>

<svelte:head><title>Студия записи — Теремок</title></svelte:head>
{#if data.content?.isSuccess && data.takes && data.user}
	{#key data.workId + ':' + data.roleId + ':' + data.user.id}
		<StudioPage
			content={data.content.data}
			takes={data.takes}
			roleId={data.roleId.toLowerCase()}
			userId={data.user.id}
		/>
	{/key}
{:else if data.content && !data.content.isSuccess}
	<section class="panel stack">
		<h1>Студия записи</h1>
		<Feedback errs={data.content.errs} />
		<div>
			<a
				class="button secondary"
				href={resolve('/(public)/works/[workId]', { workId: data.workId })}
			>
				К произведению
			</a>
		</div>
	</section>
{/if}
