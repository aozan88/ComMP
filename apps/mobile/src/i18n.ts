/**
 * UI strings. AF runs in Turkish; Budox in German with Turkish as a second
 * language (DISCUSSION.md D-15). Small on purpose: no i18n dependency until the
 * string count or plural rules need one.
 */
import type { ProductKey } from '@commp/ui-tokens';

const tr = {
  'tab.home': 'Ana sayfa',
  'tab.profile': 'Profil',
  'common.retry': 'Tekrar dene',
  'common.loading': 'Yükleniyor…',
  'common.error': 'Bir şeyler ters gitti.',
  'common.offline': 'Sunucuya ulaşılamıyor. Bağlantını kontrol et.',
  'auth.title': 'Giriş yap',
  'auth.intro': 'E-posta adresini veya telefon numaranı yaz; sana tek kullanımlık bir kod gönderelim.',
  'auth.contact': 'E-posta veya telefon',
  'auth.sendCode': 'Kod gönder',
  'auth.codeSent': 'Bu adres kayıtlıysa bir kod gönderdik. Kodu aşağıya yaz.',
  'auth.code': 'Kod',
  'auth.verify': 'Giriş yap',
  'auth.changeContact': 'Başka bir adres kullan',
  'auth.invalidCode': 'Kod geçersiz ya da süresi dolmuş.',
  'auth.tooMany': 'Çok fazla deneme. Biraz bekleyip tekrar dene.',
  'auth.signOut': 'Çıkış yap',
  'auth.signInPrompt': 'Bu bölümü görmek için giriş yap.',
  'auth.devHint': 'Geliştirme ortamı: kod API konsolunda görünür.',
  'profile.relationships': 'İlişkiler',
  'profile.roles': 'Yetkiler',
  'profile.noRoles': 'Yetki ataması yok.',
  'profile.defaultBranch': 'Varsayılan şube',
  'profile.activeBranch': 'Aktif şube',
  'profile.switchBranch': 'Şube değiştir',
  'relationship.Attendant': 'Katılımcı',
  'relationship.Member': 'Üye',
  'relationship.Volunteer': 'Gönüllü',
  'state.Active': 'aktif',
  'state.Paused': 'askıda',
  'state.Ended': 'sona erdi',
  'auth.devFill': 'Geliştirme kodunu getir',
  'profile.contact': 'Giriş adresi',
  'profile.branchSwitched': 'Aktif şube değişti.',
  'role.Instructor': 'Eğitmen',
  'role.Editor': 'Editör',
  'role.EventManager': 'Etkinlik yöneticisi',
  'role.Finance': 'Finans',
  'role.BranchAdmin': 'Şube yöneticisi',
  'role.OrgAdmin': 'Organizasyon yöneticisi',
  'role.Sysadmin': 'Sistem yöneticisi',
  'role.Owner': 'Sahip',
  'home.status': 'Sistem durumu',
  'home.apiUnreachable': 'API erişilemiyor',
  'home.wrongProduct': 'Bu uygulama başka bir ürünün API’sine bağlı.',
} as const;

export type MessageKey = keyof typeof tr;

const de: Record<MessageKey, string> = {
  'tab.home': 'Start',
  'tab.profile': 'Profil',
  'common.retry': 'Erneut versuchen',
  'common.loading': 'Wird geladen…',
  'common.error': 'Etwas ist schiefgelaufen.',
  'common.offline': 'Server nicht erreichbar. Bitte Verbindung prüfen.',
  'auth.title': 'Anmelden',
  'auth.intro': 'Gib deine E-Mail-Adresse oder Telefonnummer ein; wir schicken dir einen Einmalcode.',
  'auth.contact': 'E-Mail oder Telefon',
  'auth.sendCode': 'Code senden',
  'auth.codeSent': 'Falls die Adresse registriert ist, haben wir einen Code gesendet. Gib ihn unten ein.',
  'auth.code': 'Code',
  'auth.verify': 'Anmelden',
  'auth.changeContact': 'Andere Adresse verwenden',
  'auth.invalidCode': 'Der Code ist ungültig oder abgelaufen.',
  'auth.tooMany': 'Zu viele Versuche. Bitte warte kurz.',
  'auth.signOut': 'Abmelden',
  'auth.signInPrompt': 'Melde dich an, um diesen Bereich zu sehen.',
  'auth.devHint': 'Entwicklungsumgebung: Der Code erscheint in der API-Konsole.',
  'profile.relationships': 'Beziehungen',
  'profile.roles': 'Berechtigungen',
  'profile.noRoles': 'Keine Rollen zugewiesen.',
  'profile.defaultBranch': 'Standardstandort',
  'profile.activeBranch': 'Aktiver Standort',
  'profile.switchBranch': 'Standort wechseln',
  'relationship.Attendant': 'Teilnehmer',
  'relationship.Member': 'Mitglied',
  'relationship.Volunteer': 'Ehrenamt',
  'state.Active': 'aktiv',
  'state.Paused': 'pausiert',
  'state.Ended': 'beendet',
  'auth.devFill': 'Entwicklungscode abrufen',
  'profile.contact': 'Anmeldeadresse',
  'profile.branchSwitched': 'Aktiver Standort gewechselt.',
  'role.Instructor': 'Trainer',
  'role.Editor': 'Redaktion',
  'role.EventManager': 'Veranstaltungsleitung',
  'role.Finance': 'Finanzen',
  'role.BranchAdmin': 'Standortleitung',
  'role.OrgAdmin': 'Organisationsleitung',
  'role.Sysadmin': 'Systemadministration',
  'role.Owner': 'Inhaber',
  'home.status': 'Systemstatus',
  'home.apiUnreachable': 'API nicht erreichbar',
  'home.wrongProduct': 'Diese App ist mit der API eines anderen Produkts verbunden.',
};

export type Locale = 'tr' | 'de';

const dictionaries: Record<Locale, Record<MessageKey, string>> = { tr, de };

/** Default UI language per product; editable configuration later (D-15). */
export function defaultLocale(product: ProductKey): Locale {
  return product === 'af' ? 'tr' : 'de';
}

export function translator(locale: Locale) {
  const dictionary = dictionaries[locale];
  return (key: MessageKey): string => dictionary[key];
}

/** For values that come from the API (enum names); falls back to the raw value. */
export function translateOptional(locale: Locale, key: string, fallback: string): string {
  return (dictionaries[locale] as Record<string, string>)[key] ?? fallback;
}
