<script lang="ts">
	let { status }: { status: string } = $props();
	const labels: Record<string, string> = {
		Draft: 'Черновик',
		Preparing: 'Подготовка текста',
		Published: 'Опубликовано',
		Pending: 'Публикация…',
		Queued: 'В очереди',
		Running: 'Обрабатывается',
		Succeeded: 'Готово',
		Failed: 'Ошибка'
	};
</script>

<span
	class="badge"
	class:positive={status === 'Succeeded' || status === 'Published'}
	class:negative={status === 'Failed'}
>
	{labels[status] ?? 'Неизвестный статус'}
</span>
