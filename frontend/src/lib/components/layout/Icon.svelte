<script lang="ts">
	import { HugeiconsIcon } from '@hugeicons/svelte';
	import type { ComponentProps } from 'svelte';
	let {
		icon,
		size = 20
	}: {
		icon: ComponentProps<typeof HugeiconsIcon>['icon'];
		size?: number;
	} = $props();
</script>

<span aria-hidden="true"><HugeiconsIcon {icon} {size} strokeWidth={1.6} /></span>
