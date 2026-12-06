<script lang="ts">
	import { ViewIcon, ViewOffIcon } from '@hugeicons/core-free-icons';
	import type { HTMLInputAttributes } from 'svelte/elements';
	import Icon from '../layout/Icon.svelte';

	interface Props extends HTMLInputAttributes {
		value: string;
	}

	let { value = $bindable(), ...attributes }: Props = $props();
	let visible = $state(false);
</script>

<div class="password-control">
	<input {...attributes} type={visible ? 'text' : 'password'} bind:value />
	<button
		class="password-toggle"
		type="button"
		aria-label={visible ? 'Скрыть пароль' : 'Показать пароль'}
		aria-controls={attributes.id}
		onclick={() => (visible = !visible)}
	>
		<Icon icon={visible ? ViewOffIcon : ViewIcon} size={19} />
	</button>
</div>

<style>
	.password-control {
		position: relative;
		display: flex;
		align-items: center;
	}

	input {
		width: 100%;
		padding-right: 3.125rem;
	}

	.password-toggle {
		position: absolute;
		right: 0.375rem;
		display: grid;
		place-items: center;
		width: 2.125rem;
		height: 2.125rem;
		padding: 0;
		border-radius: 0.375rem;
		color: var(--muted);
	}

	.password-toggle:hover {
		background: var(--pale);
		color: var(--green-hover);
	}
</style>
