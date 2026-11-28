<script lang="ts">
	import { untrack } from 'svelte';
	import { StudioPageState } from '../studio-page-state.svelte';
	import TakeName from './TakeName.svelte';
	import { errMessage } from '#lib/ts/errors/ru.ts';
	let { roleId }: { roleId: string } = $props();
	const state = new StudioPageState(untrack(() => roleId));
	// TODO: load real takes from the server.
</script>

<svelte:head><title>Студия — Теремок</title></svelte:head>
<section class="panel">
	<h1>Студия записи</h1>
	<p class="muted">
		Образец page-state и локального компонента; микрофон и API ещё не реализованы.
	</p>
	<div class="toolbar">
		<label>
			Сортировка <select bind:value={state.sort}>
				<option value="date">По дате</option><option value="duration">
					По длине
				</option><option value="name">По имени</option>
			</select>
		</label>
		<button
			type="button"
			class:reversed={state.direction === 'asc'}
			aria-label={state.direction === 'asc' ? 'По возрастанию' : 'По убыванию'}
			onclick={() => state.toggleDirection()}
		>
			↓
		</button>
	</div>
	{#each state.sortedTakes as take (take.id)}
		<TakeName
			name={take.name}
			busy={state.busyTakeId === take.id}
			onSave={(name) => state.renameTake(take.id, name)}
		/>
	{/each}
	{#each state.errs as err, index (index)}<p class="field-error">{errMessage(err)}</p>{/each}
</section>

<style>
	.toolbar {
		display: flex;
		align-items: center;
		gap: 12px;
	}

	.reversed {
		transform: scaleY(-1);
	}
</style>
