<script lang="ts">
	let {
		name,
		busy = false,
		onSave
	}: {
		name: string;
		busy?: boolean;
		onSave: (name: string) => Promise<boolean>;
	} = $props();
	let editing = $state(false);
	let draft = $state('');
	function start() {
		draft = name;
		editing = true;
	}
	async function save() {
		if (!busy && (await onSave(draft))) editing = false;
	}
</script>

<div class="take-name">
	{#if editing}
		<input
			aria-label="Название дубля"
			bind:value={draft}
			maxlength="80"
			disabled={busy}
			onkeydown={(event) => {
				if (event.key === 'Enter') void save();
				if (event.key === 'Escape') editing = false;
			}}
		/>
		<button
			type="button"
			aria-label="Сохранить название"
			disabled={busy}
			onclick={() => void save()}
		>
			✓
		</button>
		<button
			type="button"
			aria-label="Отменить переименование"
			disabled={busy}
			onclick={() => (editing = false)}
		>
			×
		</button>
	{:else}
		<span title={name}>{name}</span>
		<button type="button" aria-label="Переименовать дубль" onclick={start}>✎</button>
		<span></span>
	{/if}
</div>

<style>
	.take-name {
		display: grid;
		grid-template-columns: minmax(0, 1fr) 32px 32px;
		align-items: center;
		gap: 4px;
		height: 40px;
	}

	input,
	span {
		width: 100%;
		min-width: 0;
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
	}
</style>
