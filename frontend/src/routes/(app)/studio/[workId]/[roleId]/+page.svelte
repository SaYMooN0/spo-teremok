<script lang="ts">
	import type { PageProps } from './$types';
	import StudioPage from './_c_page/StudioPage.svelte';
	let { data }: PageProps = $props();
</script>

{#key data.roleId}
	<StudioPage roleId={data.roleId} />
{/key}
