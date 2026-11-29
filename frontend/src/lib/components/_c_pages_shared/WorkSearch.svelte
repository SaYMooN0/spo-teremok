<script lang="ts">
	import { Search01Icon } from '@hugeicons/core-free-icons';
	import Icon from '../layout/Icon.svelte';
	let {
		search,
		sort,
		direction,
		admin = false
	}: { search: string; sort: string; direction: string; admin?: boolean } = $props();
</script>

<form class="search" method="GET">
	<div class="field">
		<label for="work-search">Поиск</label><input
			id="work-search"
			type="search"
			name="search"
			value={search}
			maxlength="200"
			placeholder="Название или автор"
		/>
	</div>
	<div class="field">
		<label for="work-sort">Сортировка</label><select id="work-sort" name="sort" value={sort}>
			<option value={admin ? 'updatedAt' : 'publishedAt'}>
				{admin ? 'По обновлению' : 'По дате публикации'}
			</option><option value="title">По названию</option><option value="author">
				По автору
			</option>
		</select>
	</div>
	<div class="field">
		<label for="work-direction">Порядок</label><select
			id="work-direction"
			name="direction"
			value={direction}
		>
			<option value="desc">По убыванию</option><option value="asc">По возрастанию</option>
		</select>
	</div>
	<button class="button"><Icon icon={Search01Icon} size={18} /> Найти</button>
</form>
