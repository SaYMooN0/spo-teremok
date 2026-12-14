<script lang="ts">
	import '@fontsource/golos-text/cyrillic-400.css';
	import '@fontsource/golos-text/cyrillic-500.css';
	import '@fontsource/golos-text/cyrillic-600.css';
	import '@fontsource/golos-text/cyrillic-700.css';
	import '@fontsource/golos-text/latin-400.css';
	import '@fontsource/golos-text/latin-500.css';
	import '@fontsource/golos-text/latin-600.css';
	import '@fontsource/golos-text/latin-700.css';
	import '../app.css';
	import { page } from '$app/state';
	import { asset, resolve } from '$app/paths';
	import {
		BookOpen01Icon,
		ChartHistogramIcon,
		Folder01Icon,
		HeadphonesIcon
	} from '@hugeicons/core-free-icons';
	import { Toaster } from 'svelte-sonner';
	import AccountMenu from '#lib/components/layout/AccountMenu.svelte';
	import Brand from '#lib/components/layout/Brand.svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import type { LayoutProps } from './$types';

	let { data, children }: LayoutProps = $props();
	const route = $derived(page.route.id ?? '');
	const auth = $derived(route.startsWith('/(auth)/'));
	const unrestricted = $derived(data.user?.emailConfirmed && !data.user.mustChangePassword);
	const studio = $derived(route.startsWith('/(app)/studio/'));
</script>

<svelte:head>
	<title>Теремок — библиотека голосов</title>
	<meta name="description" content="Библиотека произведений и студия озвучивания по ролям" />
	<link rel="icon" type="image/svg+xml" href={asset('favicon.svg')} />
</svelte:head>

<a class="skip-link" href="#main">К основному содержимому</a>
{#if auth}
	{@render children()}
{:else}
	<div class="app-shell">
		<aside class="sidebar">
			<div class="brand-slot"><Brand /></div>
			<nav aria-label="Основная навигация">
				<div class="nav-label">Библиотека</div>
				<a
					href={resolve('/(public)/works')}
					aria-current={route.startsWith('/(public)/works') ? 'page' : undefined}
				>
					<Icon icon={BookOpen01Icon} /> Все произведения
				</a>
				{#if unrestricted}
					<a
						href={resolve('/(app)/renders')}
						aria-current={route === '/(app)/renders' ? 'page' : undefined}
					>
						<Icon icon={HeadphonesIcon} /> Мои сборки
					</a>
					{#if data.user?.isAdmin}
						<div class="nav-label management-label">Управление</div>
						<a
							href={resolve('/(admin)/admin/works')}
							aria-current={route.startsWith('/(admin)/admin/works')
								? 'page'
								: undefined}
						>
							<Icon icon={Folder01Icon} /> Произведения
						</a>
						<a
							href={resolve('/(admin)/admin/statistics')}
							aria-current={route === '/(admin)/admin/statistics'
								? 'page'
								: undefined}
						>
							<Icon icon={ChartHistogramIcon} /> Статистика
						</a>
					{/if}
				{/if}
			</nav>
			<div class="account-slot">
				{#if data.user}
					<AccountMenu
						name={data.user.displayName}
						email={data.user.email}
						admin={data.user.isAdmin}
					/>
				{:else}
					<a class="button secondary" href={resolve('/(auth)/login')}>Войти</a>
				{/if}
			</div>
		</aside>
		<main class:studio id="main" tabindex="-1">{@render children()}</main>
	</div>
{/if}
<Toaster richColors position="bottom-right" />

<style>
	.app-shell {
		--sidebar-width: 16.5rem;
		--page-gutter: 2.875rem;

		min-height: 100vh;
	}

	.sidebar {
		position: fixed;
		inset: 0 auto 0 0;
		z-index: 10;
		display: flex;
		flex-direction: column;
		width: var(--sidebar-width);
		padding: 0 1.125rem;
		border-right: 1px solid var(--line);
		background: white;
	}

	.brand-slot {
		display: flex;
		align-items: center;
		min-height: 6.625rem;
		padding-inline: 0.75rem;
	}

	.nav-label {
		margin: 0.75rem 1rem 1rem;
		color: var(--muted);
		font-size: 0.8125rem;
	}

	.management-label {
		margin-top: 2.25rem;
	}

	nav {
		flex: 1;
		min-height: 0;
		overflow-y: auto;
	}

	nav a {
		display: flex;
		align-items: center;
		gap: 0.875rem;
		padding: 0.875rem 1rem;
		margin-bottom: 0.25rem;
		border-radius: 0.5rem;
		color: #5e6d63;
		font-size: 0.9375rem;
		transition:
			background 150ms,
			color 150ms;
	}

	nav a:hover {
		background: #f0f4f1;
		color: #283e30;
	}

	nav a[aria-current='page'] {
		background: #eaf3ec;
		color: #326c43;
		font-weight: 600;
	}

	.account-slot {
		display: grid;
		padding: 1rem 0;
		border-top: 1px solid var(--line);
		color: var(--muted);
	}

	main {
		min-width: 0;
		max-width: 110rem;
		padding: 2rem var(--page-gutter) 3.625rem;
		margin-left: var(--sidebar-width);
	}

	main.studio {
		height: 100dvh;
		padding: clamp(0.75rem, 2vh, 1.5rem) clamp(1rem, 2vw, 2.25rem);
		overflow: hidden;
	}

	@media (width <= 990px), (height <= 620px) {
		main.studio {
			height: auto;
			overflow: visible;
		}
	}

	@media (width <= 1100px) {
		.app-shell {
			--sidebar-width: 14.875rem;
			--page-gutter: 1.75rem;
		}
	}

	@media (width <= 720px) {
		.app-shell {
			--page-gutter: 1.125rem;
		}

		.sidebar {
			position: static;
			width: auto;
			padding: 0 var(--page-gutter) 0.5rem;
			border-right: 0;
			border-bottom: 1px solid var(--line);
		}

		.brand-slot {
			min-height: 3.75rem;
			padding-inline: 0;
		}

		nav {
			display: flex;
			flex-wrap: wrap;
			gap: 0.25rem;
			overflow: visible;
		}

		nav a {
			gap: 0.5rem;
			padding: 0.625rem;
			margin: 0;
		}

		.nav-label {
			display: none;
		}

		main {
			margin-left: 0;
			padding-block: 1.75rem 2.5rem;
		}
	}
</style>
