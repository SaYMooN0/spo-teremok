<script lang="ts">
	import { SvelteURLSearchParams } from 'svelte/reactivity';
	import { ArrowLeft01Icon, ArrowRight01Icon } from '@hugeicons/core-free-icons';
	import Icon from '../layout/Icon.svelte';
	let {
		total,
		offset,
		limit = 20,
		url
	}: {
		total: number;
		offset: number;
		limit?: number;
		url: { searchParams: { toString(): string } };
	} = $props();
	function pageUrl(index: number) {
		const params = new SvelteURLSearchParams(url.searchParams.toString());
		if (index > 0) params.set('offset', String(index));
		else params.delete('offset');
		return params.toString();
	}
</script>

{#if total > limit || offset > 0}
	<nav class="pagination" aria-label="Страницы">
		{#if offset > 0}
			<a
				class="button secondary"
				href="?{pageUrl(Math.max(0, offset - limit))}"
				rel="external"
			>
				<Icon icon={ArrowLeft01Icon} size={16} /> Назад
			</a>
		{/if}
		<span class="muted">
			{Math.min(total, offset + 1)}–{Math.min(total, offset + limit)} из {total}
		</span>
		{#if offset + limit < total}
			<a class="button secondary" href="?{pageUrl(offset + limit)}" rel="external">
				Далее <Icon icon={ArrowRight01Icon} size={16} />
			</a>
		{/if}
	</nav>
{/if}
