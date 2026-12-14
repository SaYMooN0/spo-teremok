<script lang="ts">
	import { Cancel01Icon, Edit02Icon, Tick02Icon } from '@hugeicons/core-free-icons';
	import { tick } from 'svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import type { Err } from '#lib/ts/errors/err.ts';

	let {
		name,
		busy = false,
		locked = false,
		onSave
	}: {
		name: string;
		busy?: boolean;
		locked?: boolean;
		onSave: (name: string) => Promise<Err[]>;
	} = $props();
	let editing = $state(false);
	let draft = $state('');
	let errs = $state<Err[]>([]);
	let input = $state<HTMLInputElement>();
	let edit = $state<HTMLButtonElement>();

	async function start() {
		draft = name;
		editing = true;
		await tick();
		input?.focus();
		input?.select();
	}

	async function finish() {
		errs = [];
		editing = false;
		await tick();
		edit?.focus();
	}

	async function save() {
		if (busy || locked) return;
		errs = await onSave(draft);
		if (!errs.length) await finish();
		else {
			await tick();
			input?.focus();
		}
	}
</script>

<div class="name-stack">
	<div class="take-name">
		{#if editing}
			<input
				aria-label="Название дубля"
				aria-invalid={errs.length > 0}
				bind:this={input}
				bind:value={draft}
				maxlength="80"
				disabled={busy}
				onkeydown={(event) => {
					if (busy) return;
					if (event.key === 'Enter') {
						event.preventDefault();
						void save();
					}
					if (event.key === 'Escape') {
						event.preventDefault();
						void finish();
					}
				}}
			/>
			<button
				class="icon-button"
				type="button"
				aria-label="Сохранить название"
				title="Сохранить название"
				disabled={busy || locked}
				onclick={save}
			>
				<Icon icon={Tick02Icon} size={17} />
			</button>
			<button
				class="icon-button"
				type="button"
				aria-label="Отменить переименование"
				title="Отменить переименование"
				disabled={busy}
				onclick={finish}
			>
				<Icon icon={Cancel01Icon} size={17} />
			</button>
		{:else}
			<span class="name-text" title={name}>{name}</span>
			<button
				class="icon-button"
				type="button"
				aria-label="Переименовать дубль"
				title="Переименовать дубль"
				bind:this={edit}
				disabled={busy || locked}
				onclick={start}
			>
				<Icon icon={Edit02Icon} size={17} />
			</button>
		{/if}
	</div>
	{#if errs.length}<Feedback {errs} />{/if}
</div>

<style>
	.name-stack {
		min-width: 0;
	}

	.take-name {
		display: grid;
		grid-template-columns: minmax(0, 1fr) auto auto;
		align-items: center;
		gap: 0.375rem;
		min-height: 32px;
	}

	.icon-button {
		width: 28px;
		min-height: 28px;
		border-radius: 0.4375rem;
	}

	.take-name:has(.name-text) {
		grid-template-columns: minmax(0, max-content) auto;
		justify-content: start;
	}

	input,
	.name-text {
		width: 100%;
		min-width: 0;
		height: 32px;
		min-height: 32px;
		padding: 0.375rem 0.5rem;
		overflow: hidden;
		border: 1px solid transparent;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	input {
		border-color: var(--line);
	}

	input:focus-visible {
		border-color: var(--green);
		outline-offset: -2px;
	}

	.name-text {
		padding-inline: 0;
		font-size: 1.0625rem;
		font-weight: 600;
	}
</style>
