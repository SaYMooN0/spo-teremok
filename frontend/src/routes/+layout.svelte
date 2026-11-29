<script lang="ts">
	import '@fontsource/golos-text/cyrillic-400.css';
	import '@fontsource/golos-text/cyrillic-600.css';
	import '@fontsource/golos-text/latin-400.css';
	import '@fontsource/golos-text/latin-600.css';
	import '../app.css';
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import {
		BookOpen01Icon,
		ChartUpIcon,
		Folder01Icon,
		HeadphonesIcon,
		UserCircleIcon
	} from '@hugeicons/core-free-icons';
	import { Toaster } from 'svelte-sonner';
	import Icon from '#lib/components/layout/Icon.svelte';
	import type { LayoutProps } from './$types';
	let { data, children }: LayoutProps = $props();
	const unrestricted = $derived(data.user?.emailConfirmed && !data.user.mustChangePassword);
</script>

<div class="app-shell">
	<aside class="sidebar">
		<a class="brand" href={resolve('/(public)/works')}>
			<span class="brand-mark"><Icon icon={HeadphonesIcon} size={22} /></span>Теремок
		</a>
		<nav class="navigation" aria-label="Основное меню">
			<a
				href={resolve('/(public)/works')}
				aria-current={page.route.id?.startsWith('/(public)/works') ? 'page' : undefined}
			>
				<Icon icon={BookOpen01Icon} /> Библиотека
			</a>
			{#if unrestricted}
				<a
					href={resolve('/(app)/renders')}
					aria-current={page.route.id === '/(app)/renders' ? 'page' : undefined}
				>
					<Icon icon={HeadphonesIcon} /> Мои сборки
				</a>
				{#if data.user?.isAdmin}
					<a
						href={resolve('/(admin)/admin/works')}
						aria-current={page.route.id?.startsWith('/(admin)/admin/works')
							? 'page'
							: undefined}
					>
						<Icon icon={Folder01Icon} /> Произведения
					</a>
					<a
						href={resolve('/(admin)/admin/statistics')}
						aria-current={page.route.id === '/(admin)/admin/statistics'
							? 'page'
							: undefined}
					>
						<Icon icon={ChartUpIcon} /> Статистика
					</a>
				{/if}
			{/if}
		</nav>
	</aside>
	<div class="workspace">
		<header class="topbar">
			<span class="muted">Совместная озвучка</span>
			{#if data.user}
				<a class="button secondary user-link" href={resolve('/(app)/account')}>
					<Icon icon={UserCircleIcon} /> <span>{data.user.displayName}</span>
				</a>
			{:else}
				<a class="button secondary" href={resolve('/(auth)/login')}>Войти</a>
			{/if}
		</header>
		<main id="main">{@render children()}</main>
	</div>
</div>
<Toaster richColors position="bottom-right" />
