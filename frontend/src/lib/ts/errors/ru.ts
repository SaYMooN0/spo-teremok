import type { Err } from './err';

const messages: Record<string, (args: Record<string, unknown>) => string> = {
	'validation.required': () => 'Заполните поле.',
	'validation.email': () => 'Введите корректный email.',
	'validation.id': () => 'Некорректный идентификатор.',
	'validation.length': ({ min, max }) =>
		'Длина должна быть от ' + min + ' до ' + max + ' символов.',
	'auth.email_already_used': () => 'Этот email уже используется.',
	'auth.required': () => 'Войдите в аккаунт.',
	'network.unavailable': () => 'Нет связи с сервером. Повторите попытку.',
	'request.content_type': () => 'Неверный формат запроса.',
	'request.invalid_json': () => 'Некорректный запрос.',
	'request.body_required': () => 'Не переданы данные запроса.',
	'request.too_large': () => 'Файл слишком большой.',
	'content.fragment_too_long': () => 'Разделите слишком длинную реплику.',
	'scaffold.not_implemented': () => 'Этот сценарий ещё не реализован.',
	'server.unexpected': () => 'Произошла ошибка. Повторите попытку.'
};
export const errMessage = (err: Err): string =>
	messages[err.code]?.(err.args ?? {}) ?? 'Не удалось выполнить действие.';
