import type { Err } from './err';

const messages: Record<string, string> = {
	'validation.required': 'Заполните поле.',
	'validation.email': 'Введите корректный email.',
	'validation.id': 'Некорректный идентификатор.',
	'validation.length': 'Проверьте длину значения.',
	'validation.invalid': 'Проверьте значение поля.',
	'validation.pagination': 'Некорректная страница списка.',
	'validation.sort': 'Некорректный порядок сортировки.',
	'validation.audio_format': 'Выберите MP3, WAV или OGG.',
	'validation.take_name': 'Введите название от 1 до 80 символов.',
	'validation.idempotency_key': 'Не удалось повторить запрос. Обновите страницу.',
	'auth.email_already_used': 'Этот email уже используется.',
	'auth.required': 'Войдите в аккаунт.',
	'auth.unauthorized': 'Войдите в аккаунт.',
	'auth.forbidden': 'Недостаточно прав для этого действия.',
	'auth.invalid_credentials': 'Почта или пароль введены неверно.',
	'auth.invalid_current_password': 'Текущий пароль введён неверно.',
	'auth.invalid_token': 'Ссылка недействительна или уже использована. Запросите новое письмо.',
	'auth.password_unchanged': 'Выберите пароль, отличный от текущего.',
	'auth.password_mismatch': 'Пароли не совпадают.',
	'network.unavailable': 'Нет связи с сервером. Повторите попытку.',
	'request.content_type': 'Неверный формат запроса.',
	'request.invalid_json': 'Некорректный запрос.',
	'request.invalid_multipart': 'Не удалось прочитать данные загрузки.',
	'request.invalid': 'Некорректный запрос.',
	'request.invalid_value': 'Проверьте значение поля.',
	'request.body_required': 'Не переданы данные запроса.',
	'request.too_large': 'Файл превышает 100 МБ.',
	'request.not_found': 'Запрошенные данные не найдены.',
	'request.conflict': 'Данные изменились. Обновите страницу и повторите попытку.',
	'request.idempotency_conflict': 'Ключ этого запроса уже использован с другими данными.',
	'request.rate_limited': 'Слишком много запросов. Повторите попытку позже.',
	'work.not_found': 'Произведение не найдено.',
	'work.changed': 'Черновик изменился. Обновите страницу.',
	'work.published_immutable': 'Опубликованное произведение нельзя изменить или удалить.',
	'work.readiness_unavailable': 'Статус подготовки текста временно недоступен.',
	'content.duplicate_key': 'Ключ уже используется.',
	'content.unknown_role': 'Выберите существующую роль.',
	'content.unused_role': 'Назначьте роли хотя бы одну реплику.',
	'content.fragment_too_long': 'Разделите слишком длинную реплику.',
	'content.work_too_large': 'Текст произведения слишком велик.',
	'content.unsupported_schema_version': 'Версия схемы не поддерживается.',
	'content.work_not_found': 'Текст произведения не найден.',
	'content.role_not_found': 'Роль не найдена.',
	'content.fragment_not_found': 'Реплика не найдена.',
	'content.unavailable': 'Текст произведения временно недоступен.',
	'audio.invalid': 'Не удалось прочитать аудио. Загрузите файл WAV, MP3, OGG или WebM.',
	'audio.duration_out_of_range': 'Длительность дубля выходит за указанный для реплики диапазон.',
	'audio.range': 'Не удалось воспроизвести выбранный фрагмент аудио.',
	'audio.microphone':
		'Не удалось включить микрофон. Проверьте разрешения и выбранное устройство.',
	'audio.recorder_unsupported':
		'В этом браузере запись с микрофона недоступна. Загрузите готовое аудио.',
	'take.not_found': 'Дубль не найден.',
	'publication.not_found': 'Публикация роли не найдена.',
	'publication.invalid_selection': 'Выберите по одному своему дублю для каждой реплики роли.',
	'publication.failed': 'Публикация роли завершилась ошибкой.',
	'recordings.content_unavailable': 'Содержание произведения временно недоступно.',
	'recordings.idempotency_conflict': 'Ключ этого запроса уже использован с другими данными.',
	'recordings.incomplete_publication': 'В одной из озвучек не хватает реплик.',
	'recordings.invalid_format': 'Выберите MP3, WAV или OGG.',
	'recordings.invalid_selections': 'Выберите по одной опубликованной озвучке для каждой роли.',
	'recordings.output_not_found': 'Аудиофайл не найден.',
	'recordings.render_not_found': 'Сборка не найдена.',
	'recordings.render_encoding_failed': 'Не удалось преобразовать аудио.',
	'recordings.render_invalid_input': 'В исходной озвучке есть повреждённое аудио.',
	'recordings.render_storage_unavailable': 'Хранилище аудио временно недоступно.',
	'recordings.render_timeout': 'Обработка сборки заняла слишком много времени.',
	'recordings.render_unavailable': 'Сборка временно недоступна.',
	'recordings.lease_expired': 'Обработка сборки прервалась.',
	'server.unexpected': 'Произошла ошибка. Повторите попытку.'
};

export function errMessage(err: Err) {
	if (
		err.code === 'validation.length' &&
		typeof err.args?.min === 'number' &&
		typeof err.args.max === 'number'
	) {
		return 'Длина должна быть от ' + err.args.min + ' до ' + err.args.max + ' символов.';
	}
	return messages[err.code] ?? 'Не удалось выполнить действие. Повторите попытку.';
}
