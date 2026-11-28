<script lang="ts">
	import '@fontsource/golos-text/cyrillic-400.css';
	import '@fontsource/golos-text/cyrillic-600.css';
	import '@fontsource/golos-text/latin-400.css';
	import '../app.css';
	import { resolve } from '$app/paths';
	import { Toaster } from 'svelte-sonner';
	import type { LayoutProps } from './$types';
	let { children }: LayoutProps = $props();
</script>

<div class="app-shell">
	<aside>
		<a class="brand" href={resolve('/(public)/works')}>Теремок</a>
		<nav><a href={resolve('/(public)/works')}>Библиотека</a></nav>
	</aside>
	<div>
		<header><span>Совместная озвучка</span><a href={resolve('/(auth)/login')}>Войти</a></header>
		<main>{@render children()}</main>
	</div>
</div>
<Toaster richColors position="bottom-right" />
