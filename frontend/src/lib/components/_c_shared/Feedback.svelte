<script lang="ts">
	import type { Err } from '#lib/ts/errors/err.ts';
	import { errMessage } from '#lib/ts/errors/ru.ts';

	let { errs = [], field, id }: { errs?: Err[]; field?: string; id?: string } = $props();
	const errors = $derived(field === undefined ? errs : errs.filter((err) => err.field === field));
</script>

{#if errors.length}
	<ul {id} class={field ? 'field-error' : 'error-list'} role="alert">
		{#each errors as err, index (index)}
			<li>{errMessage(err)}</li>
		{/each}
	</ul>
{/if}
