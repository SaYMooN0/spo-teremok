<script lang="ts">
	import { resolve } from '$app/paths';
	import { BookOpen01Icon } from '@hugeicons/core-free-icons';
	import Icon from './Icon.svelte';
</script>

<a class="brand" href={resolve('/(public)/works')} aria-label="Теремок — библиотека">
	<span class="brand-symbol"><Icon icon={BookOpen01Icon} size={25} /></span>
	<span>теремок<span class="brand-dot">.</span></span>
</a>

<style>
	.brand {
		display: flex;
		align-items: center;
		gap: 0.625rem;
		width: fit-content;
		font-size: 1.8125rem;
		font-weight: 700;
		letter-spacing: -0.04em;
	}

	.brand-symbol {
		display: flex;
		align-items: center;
		color: var(--green);
	}

	.brand-dot {
		color: var(--green);
	}
</style>
