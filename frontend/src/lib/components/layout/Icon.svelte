<script lang="ts">
	import { HugeiconsIcon } from '@hugeicons/svelte';
	import type { ComponentProps } from 'svelte';

	interface Props {
		icon: ComponentProps<typeof HugeiconsIcon>['icon'];
		size?: number;
		strokeWidth?: number;
	}

	let { icon, size = 20, strokeWidth = 1.65 }: Props = $props();
</script>

<span aria-hidden="true"><HugeiconsIcon {icon} {size} {strokeWidth} /></span>

<style>
	span {
		display: inline-flex;
		flex-shrink: 0;
	}
</style>
