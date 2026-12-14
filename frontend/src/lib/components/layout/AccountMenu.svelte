<script lang="ts">
	import { afterNavigate, goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { ArrowDown01Icon, Logout01Icon, Settings01Icon } from '@hugeicons/core-free-icons';
	import { tick } from 'svelte';
	import Feedback from '../_c_shared/Feedback.svelte';
	import { apiRequest, jsonRequest } from '#lib/ts/backend-communication/api-client.ts';
	import type { Err } from '#lib/ts/errors/err.ts';
	import Icon from './Icon.svelte';

	interface Props {
		name: string;
		email: string;
		admin: boolean;
	}

	let { name, email, admin }: Props = $props();
	let open = $state(false);
	let busy = $state(false);
	let errs = $state<Err[]>([]);
	let root: HTMLDivElement;
	let trigger: HTMLButtonElement;
	let menu = $state<HTMLDivElement>();

	const menuItems = () =>
		Array.from(menu?.querySelectorAll<HTMLElement>('[role="menuitem"]:not(:disabled)') ?? []);

	function close(restoreFocus = false) {
		open = false;
		if (restoreFocus) trigger?.focus();
	}

	async function show(last = false) {
		open = true;
		await tick();
		const items = menuItems();
		items.at(last ? -1 : 0)?.focus();
	}

	function moveFocus(event: KeyboardEvent) {
		if (event.key === 'Escape') {
			event.preventDefault();
			event.stopPropagation();
			close(true);
			return;
		}
		if (event.key === 'Tab') {
			close(true);
			return;
		}
		if (!['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) return;
		event.preventDefault();
		const items = menuItems();
		const current = items.findIndex((item) => item === document.activeElement);
		if (event.key === 'Home') items[0]?.focus();
		else if (event.key === 'End') items.at(-1)?.focus();
		else
			items[
				(current + (event.key === 'ArrowUp' ? -1 : 1) + items.length) % items.length
			]?.focus();
	}

	async function logout() {
		if (busy) return;
		busy = true;
		errs = [];
		try {
			const result = await apiRequest(
				fetch,
				resolve('/api/v1/[...path]', { path: 'auth/logout' }),
				jsonRequest('POST')
			);
			if (result.isSuccess || result.errs.some((err) => err.code === 'auth.required')) {
				await goto(resolve('/(public)/works'), { invalidateAll: true });
			} else {
				errs = result.errs;
				await tick();
				if (open) menuItems()[0]?.focus();
			}
		} finally {
			busy = false;
		}
	}

	afterNavigate(() => close());
</script>

<svelte:window
	onpointerdown={(event) => {
		if (open && event.target instanceof Node && !root.contains(event.target)) close();
	}}
/>
<div
	class="account"
	bind:this={root}
	onfocusout={(event) => {
		if (event.relatedTarget instanceof Node && !root.contains(event.relatedTarget)) close();
	}}
>
	<button
		class="user"
		type="button"
		bind:this={trigger}
		aria-label={'Меню пользователя: ' + name}
		aria-haspopup="menu"
		aria-expanded={open}
		aria-controls={open ? 'account-menu' : undefined}
		onclick={() => (open ? close() : show())}
		onkeydown={(event) => {
			if (event.key === 'Escape' && open) moveFocus(event);
			if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
				event.preventDefault();
				void show(event.key === 'ArrowUp');
			}
		}}
	>
		<span class="avatar" aria-hidden="true">
			{Array.from(name.trim())[0]?.toLocaleUpperCase('ru') ?? 'Т'}
		</span>
		<span class="user-name">{name}</span>
		<span class="chevron" class:open><Icon icon={ArrowDown01Icon} size={16} /></span>
	</button>
	{#if open}
		<div
			class="account-menu"
			id="account-menu"
			role="menu"
			tabindex="-1"
			aria-label="Учётная запись"
			bind:this={menu}
			onkeydown={moveFocus}
		>
			<div class="account-info" role="presentation">
				<strong>{name}</strong>
				<span>{email}{admin ? ' · Администратор' : ''}</span>
			</div>
			<a href={resolve('/(app)/account')} role="menuitem" tabindex="-1">
				<Icon icon={Settings01Icon} size={18} /> Настройки профиля
			</a>
			<div class="menu-divider" role="separator"></div>
			<button
				class="logout"
				type="button"
				role="menuitem"
				tabindex="-1"
				aria-disabled={busy}
				onclick={logout}
			>
				<Icon icon={Logout01Icon} size={18} />
				{busy ? 'Выходим…' : 'Выйти'}
			</button>
			{#if errs.length}<div class="menu-error"><Feedback {errs} /></div>{/if}
		</div>
	{/if}
</div>

<style>
	.account {
		position: relative;
		min-width: 0;
	}

	.user {
		display: flex;
		align-items: center;
		gap: 0.75rem;
		width: 100%;
		padding: 0.375rem 0.625rem 0.375rem 0.375rem;
		border-radius: 0.625rem;
		font-size: 0.9375rem;
		transition:
			background 150ms,
			transform 150ms;
	}

	.user:hover,
	.user[aria-expanded='true'] {
		background: var(--pale);
	}

	.user:active {
		transform: scale(0.98);
	}

	.user-name {
		max-width: min(14rem, 38vw);
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	.avatar {
		display: grid;
		flex-shrink: 0;
		place-items: center;
		width: 2.25rem;
		height: 2.25rem;
		border-radius: 50%;
		background: #e3ede5;
		color: #356a44;
		font-weight: 600;
	}

	.chevron {
		display: flex;
		margin-left: auto;
		color: var(--muted);
		transition: transform 150ms;
		transform: rotate(180deg);
	}

	.chevron.open {
		transform: none;
	}

	.account-menu {
		position: absolute;
		bottom: calc(100% + 0.625rem);
		left: 0;
		z-index: 20;
		width: min(20.75rem, calc(100vw - 2.5rem));
		max-height: calc(100dvh - 6rem);
		padding: 0.375rem;
		overflow-y: auto;
		border-radius: 0.875rem;
		background: white;
		box-shadow: 0 0.875rem 2.5rem #19332629;
		animation: appear 140ms ease-out;
	}

	.account-info {
		display: grid;
		gap: 0.375rem;
		padding: 0.875rem 0.75rem 1rem;
		overflow-wrap: anywhere;
	}

	.account-info strong {
		font-size: 0.9375rem;
	}

	.account-info span {
		color: var(--muted);
		font-size: 0.8125rem;
	}

	.account-menu a,
	.account-menu button {
		display: flex;
		align-items: center;
		gap: 0.75rem;
		width: 100%;
		padding: 0.75rem;
		border-radius: 0.5rem;
		font-size: 0.9375rem;
		text-align: left;
	}

	.account-menu a:hover,
	.account-menu a:focus-visible {
		background: var(--pale);
		color: var(--green);
	}

	.logout {
		color: var(--red);
	}

	.logout:hover,
	.logout:focus-visible {
		background: #fff0ee;
	}

	.account-menu :focus-visible {
		outline-offset: -2px;
	}

	.menu-divider {
		height: 1px;
		margin: 0.375rem;
		background: var(--line);
	}

	.menu-error {
		padding: 0.5rem;
	}

	@keyframes appear {
		from {
			opacity: 0;
			transform: translateY(0.25rem);
		}
	}
</style>
