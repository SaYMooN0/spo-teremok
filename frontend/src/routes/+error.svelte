<script lang="ts">
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
</script>

<svelte:head><title>Ошибка — Теремок</title></svelte:head>
<section class="panel narrow">
	<h1>
		{page.status === 404
			? 'Страница не найдена'
			: page.status === 403
				? 'Нет доступа'
				: 'Не удалось открыть страницу'}
	</h1>
	<a class="button secondary" href={resolve('/(public)/works')}>В библиотеку</a>
</section>
