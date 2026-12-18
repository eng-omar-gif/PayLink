export type Lang = 'en' | 'ar';

export interface SahlCopy {
  brand: string;
  brandSub: string;
  langSwitch: string;
  navOverview: string;
  navWallet: string;
  navBills: string;
  navTransfers: string;
  navTransactions: string;
  navNotifications: string;
  navHelp: string;
  navSettings: string;
  demoLabel: string;
  quickPay: string;
  notifTitle: string;
  viewAll: string;
  profileSettings: string;
  signOut: string;
  cancel: string;
  logoutTitle: string;
  logoutDesc: string;
  copy: string;
  copied: string;
  overviewTitle: string;
  greetingMorning: string;
  greetingSub: string;
  previewEmpty: string;
  backPopulated: string;
  alertTitle: string;
  alertDesc: string;
  payNow: string;
  availBalance: string;
  heldBalance: string;
  totalBalance: string;
  hideBal: string;
  showBal: string;
  actAddMoney: string;
  actTransfer: string;
  actPayBills: string;
  spendingTitle: string;
  thisMonth: string;
  thisWeek: string;
  spendSub: string;
  catBills: string;
  catTransfers: string;
  recentTx: string;
  seeAll: string;
  freqBillers: string;
  allBillers: string;
  emptyTxTitle: string;
  emptyTxSub: string;
  emptyTxBtn: string;
  walletTitle: string;
  demoWalletBadge: string;
  pendingAmt: string;
  walletIdentifier: string;
  addMoneyTitle: string;
  demoOnly: string;
  chooseMethod: string;
  enterAmtEgp: string;
  amtToAdd: string;
  serviceFee: string;
  freeLabel: string;
  totalAdded: string;
  reviewAddBtn: string;
  addMoreBtn: string;
  recentWalletAct: string;
  noWalletAct: string;
  noWalletActSub: string;
  confirmAddTitle: string;
  confirmAddDesc: string;
  confirmAddBtn: string;
  billsTitle: string;
  searchBillersPlaceholder: string;
  billersNote: string;
  selectedBillerLbl: string;
  meterAccountLbl: string;
  checkBillBtn: string;
  billFound: string;
  demoDataLbl: string;
  customerLbl: string;
  billPeriodLbl: string;
  amountDueLbl: string;
  totalToPayLbl: string;
  confirmBillTitle: string;
  confirmBillDesc: string;
  confirmPayBtn: string;
  viewTxBtn: string;
  backDashBtn: string;
  transfersTitle: string;
  sendMoneyTitle: string;
  availBalInline: string;
  recipientLbl: string;
  amountEgpLbl: string;
  noteOptionalLbl: string;
  reviewTransferBtn: string;
  transferSummaryTitle: string;
  recipientDemoLbl: string;
  transferFeeLbl: string;
  totalDeductedLbl: string;
  transferInstantNote: string;
  confirmTransferTitle: string;
  confirmTransferDesc: string;
  confirmSendBtn: string;
  startAnotherTransfer: string;
  transactionsTitle: string;
  searchTxPlaceholder: string;
  allTypes: string;
  allStatuses: string;
  dateCol: string;
  descCol: string;
  typeCol: string;
  amountCol: string;
  statusCol: string;
  txDetailsTitle: string;
  refNumber: string;
  dateTime: string;
  feeLbl: string;
  accountIdLbl: string;
  statusTimeline: string;
  printableReceiptBtn: string;
  backToTxBtn: string;
  notificationsTitle: string;
  notifSub: string;
  markAllRead: string;
  markRead: string;
  readLabel: string;
  caughtUpTitle: string;
  caughtUpSub: string;
  helpTitle: string;
  searchFaqPlaceholder: string;
  contactSupportTitle: string;
  contactSupportSub: string;
  categoryLbl: string;
  subjectLbl: string;
  messageLbl: string;
  sendSupportBtn: string;
  settingsTitle: string;
  myProfile: string;
  editProfile: string;
  fullName: string;
  mobileNumber: string;
  emailAddress: string;
  saveChanges: string;
  profSaved: string;
  preferences: string;
  langDirTitle: string;
  langDirDesc: string;
  securityTitle: string;
  updatePassBtn: string;
  welcomeTitle: string;
  welcomeSub: string;
  emailOrPhone: string;
  password: string;
  rememberMe: string;
  signInBtn: string;
  noAccount: string;
  createAccountLink: string;
  sendResetBtn: string;
  backToSignIn: string;
  resetTitle: string;
  createTitle: string;
  verifyTitle: string;
  footerNote: string;
}

export const SAHL_COPY: Record<Lang, SahlCopy> = {
  en: {
    brand: 'Sahl',
    brandSub: 'سهل',
    langSwitch: 'العربية',
    navOverview: 'Overview',
    navWallet: 'My Wallet',
    navBills: 'Pay Bills',
    navTransfers: 'Transfers',
    navTransactions: 'Transactions',
    navNotifications: 'Notifications',
    navHelp: 'Help & Support',
    navSettings: 'Settings',
    demoLabel: 'Wallet ID',
    quickPay: 'Quick Pay',
    notifTitle: 'Notifications',
    viewAll: 'View all',
    profileSettings: 'Profile & Settings',
    signOut: 'Sign Out',
    cancel: 'Cancel',
    logoutTitle: 'Sign out of Sahl?',
    logoutDesc: 'You will need to sign in again to access your wallet.',
    copy: 'Copy',
    copied: 'Copied!',
    overviewTitle: 'Overview',
    greetingMorning: 'Good morning',
    greetingSub: 'Your wallet, bills, and recent payments are ready when you are.',
    previewEmpty: 'Preview New User Empty State',
    backPopulated: 'Back to Populated Dashboard',
    alertTitle: 'Demo Reminder: WE Home Internet bill due in 3 days',
    alertDesc: 'Amount due: EGP 265.00 · Landline 02-2735-••••',
    payNow: 'Pay Now',
    availBalance: 'Available Wallet Balance',
    heldBalance: 'Held balance',
    totalBalance: 'Total balance',
    hideBal: 'Hide',
    showBal: 'Show',
    actAddMoney: 'Add Money',
    actTransfer: 'Transfer',
    actPayBills: 'Pay Bills',
    spendingTitle: 'Spending Summary',
    thisMonth: 'This Month',
    thisWeek: 'This Week',
    spendSub: 'Total spent across bills and transfers',
    catBills: 'Household Bills',
    catTransfers: 'Transfers',
    recentTx: 'Recent Transactions',
    seeAll: 'See all',
    freqBillers: 'Frequently Used Billers',
    allBillers: 'All billers',
    emptyTxTitle: 'No transactions yet',
    emptyTxSub:
      'When you add money, pay an electricity or mobile bill, or send money to a friend, your activity will appear here.',
    emptyTxBtn: 'Add Money to Start',
    walletTitle: 'My Wallet',
    demoWalletBadge: 'Wallet · EGP',
    pendingAmt: 'Pending Amount',
    walletIdentifier: 'Wallet Identifier',
    addMoneyTitle: 'Add Money to Wallet',
    demoOnly: 'Card top-up',
    chooseMethod: '1. Choose a demo funding method',
    enterAmtEgp: '2. Enter amount in EGP',
    amtToAdd: 'Amount to add',
    serviceFee: 'Service fee',
    freeLabel: 'EGP 0.00 (Free)',
    totalAdded: 'Total added to wallet',
    reviewAddBtn: 'Review & Add Money',
    addMoreBtn: 'Add More Money',
    recentWalletAct: 'Recent Wallet Activity',
    noWalletAct: 'No wallet funding activity yet',
    noWalletActSub: 'Use the Add Money form above to try a demo top-up.',
    confirmAddTitle: 'Confirm Add Money',
    confirmAddDesc: 'Please review your demo top-up details before confirming.',
    confirmAddBtn: 'Confirm & Add',
    billsTitle: 'Pay Bills',
    searchBillersPlaceholder: 'Search billers (e.g. Cairo Electricity, WE)...',
    billersNote: 'All billers shown are fictional demo entries',
    selectedBillerLbl: 'Selected Biller',
    meterAccountLbl: 'Meter or Account Number',
    checkBillBtn: 'Check Demo Bill Details',
    billFound: 'Demo Bill Found',
    demoDataLbl: 'Demo Data',
    customerLbl: 'Customer',
    billPeriodLbl: 'Bill Period',
    amountDueLbl: 'Amount Due',
    totalToPayLbl: 'Total to Pay',
    confirmBillTitle: 'Confirm Bill Payment',
    confirmBillDesc: 'You are about to pay this demo bill from your Sahl wallet. No real biller is contacted.',
    confirmPayBtn: 'Confirm & Pay',
    viewTxBtn: 'View Transaction',
    backDashBtn: 'Back to Dashboard',
    transfersTitle: 'Transfers',
    sendMoneyTitle: 'Send Money to a Sahl User',
    availBalInline: 'Available balance',
    recipientLbl: 'Recipient mobile number or Sahl ID',
    amountEgpLbl: 'Amount (EGP)',
    noteOptionalLbl: 'Note (optional)',
    reviewTransferBtn: 'Review Transfer',
    transferSummaryTitle: 'Transfer Summary',
    recipientDemoLbl: 'Recipient',
    transferFeeLbl: 'Transfer Fee',
    totalDeductedLbl: 'Total Deducted',
    transferInstantNote: 'Review the amount before you confirm the transfer.',
    confirmTransferTitle: 'Confirm Transfer',
    confirmTransferDesc: 'Please confirm you want to send this demo transfer.',
    confirmSendBtn: 'Confirm & Send',
    startAnotherTransfer: 'Start Another Transfer',
    transactionsTitle: 'Transactions',
    searchTxPlaceholder: 'Search by recipient, biller, or reference...',
    allTypes: 'All Types',
    allStatuses: 'All Statuses',
    dateCol: 'Date',
    descCol: 'Description',
    typeCol: 'Type',
    amountCol: 'Amount',
    statusCol: 'Status',
    txDetailsTitle: 'Transaction Details',
    refNumber: 'Reference Number',
    dateTime: 'Date & Time',
    feeLbl: 'Fee',
    accountIdLbl: 'Account ID',
    statusTimeline: 'Status Timeline',
    printableReceiptBtn: 'Print Receipt',
    backToTxBtn: 'Back to Transactions',
    notificationsTitle: 'Notifications',
    notifSub: 'Demo alerts and activity updates.',
    markAllRead: 'Mark All as Read',
    markRead: 'Mark as read',
    readLabel: 'Read',
    caughtUpTitle: "You're all caught up",
    caughtUpSub: 'New bill reminders and transfer updates will appear here.',
    helpTitle: 'Help & Support',
    searchFaqPlaceholder: 'Search help topics (e.g. bills, Arabic, fees)...',
    contactSupportTitle: 'Contact support',
    contactSupportSub: 'Browse help articles or send a support request to Sahl.',
    categoryLbl: 'Category',
    subjectLbl: 'Subject',
    messageLbl: 'Message',
    sendSupportBtn: 'Send message',
    settingsTitle: 'Profile & Settings',
    myProfile: 'My Profile',
    editProfile: 'Edit Profile',
    fullName: 'Full Name',
    mobileNumber: 'Mobile Number',
    emailAddress: 'Email Address',
    saveChanges: 'Save Changes',
    profSaved: 'Profile updated successfully.',
    preferences: 'Preferences',
    langDirTitle: 'App Language & Direction',
    langDirDesc: 'Selecting Arabic switches the entire interface to right-to-left (RTL).',
    securityTitle: 'Security',
    updatePassBtn: 'Update Password',
    welcomeTitle: 'Welcome back',
    welcomeSub: 'Sign in to manage your Egyptian pound wallet, send money, and pay everyday bills.',
    emailOrPhone: 'Email or mobile number',
    password: 'Password',
    rememberMe: 'Remember me',
    signInBtn: 'Sign In',
    noAccount: 'New to Sahl?',
    createAccountLink: 'Create an account',
    sendResetBtn: 'Send Reset Instructions',
    backToSignIn: 'Return to Sign In',
    resetTitle: 'Reset Password',
    createTitle: 'Create your account',
    verifyTitle: 'Verify Your Number',
    footerNote: 'Sahl — bill payments and wallet transfers in Egyptian pounds.',
  },
  ar: {
    brand: 'سهل',
    brandSub: 'Sahl',
    langSwitch: 'English',
    navOverview: 'نظرة عامة',
    navWallet: 'محفظتي',
    navBills: 'دفع الفواتير',
    navTransfers: 'التحويلات',
    navTransactions: 'سجل المعاملات',
    navNotifications: 'الإشعارات',
    navHelp: 'المساعدة والدعم',
    navSettings: 'الإعدادات',
    demoLabel: 'معرّف المحفظة',
    quickPay: 'دفع سريع',
    notifTitle: 'الإشعارات',
    viewAll: 'عرض الكل',
    profileSettings: 'الملف الشخصي والإعدادات',
    signOut: 'تسجيل الخروج',
    cancel: 'إلغاء',
    logoutTitle: 'تسجيل الخروج من سهل؟',
    logoutDesc: 'ستحتاج إلى تسجيل الدخول مرة أخرى للوصول إلى محفظتك.',
    copy: 'نسخ',
    copied: 'تم النسخ!',
    overviewTitle: 'نظرة عامة',
    greetingMorning: 'أهلاً',
    greetingSub: 'محفظتك وفواتيرك وآخر مدفوعاتك جاهزة عندما تحتاجها.',
    previewEmpty: 'معاينة حالة الحساب الجديد',
    backPopulated: 'العودة للوحة الرئيسية',
    alertTitle: 'تذكير تجريبي: فاتورة إنترنت WE تستحق خلال ٣ أيام',
    alertDesc: 'المبلغ المستحق: ٢٦٥٫٠٠ جنيه مصري · خط أرضي 02-2735-••••',
    payNow: 'ادفع الآن',
    availBalance: 'الرصيد المتاح في المحفظة',
    heldBalance: 'الرصيد المحجوز',
    totalBalance: 'إجمالي الرصيد',
    hideBal: 'إخفاء',
    showBal: 'إظهار',
    actAddMoney: 'إضافة رصيد',
    actTransfer: 'تحويل أموال',
    actPayBills: 'دفع الفواتير',
    spendingTitle: 'ملخص المصروفات',
    thisMonth: 'هذا الشهر',
    thisWeek: 'هذا الأسبوع',
    spendSub: 'إجمالي المدفوعات في الفواتير والتحويلات',
    catBills: 'فواتير المنزل',
    catTransfers: 'التحويلات',
    recentTx: 'أحدث المعاملات',
    seeAll: 'عرض الكل',
    freqBillers: 'الجهات الأكثر استخداماً',
    allBillers: 'كل الجهات',
    emptyTxTitle: 'لا توجد معاملات بعد',
    emptyTxSub: 'عندما تضيف رصيداً أو تدفع فاتورة كهرباء أو موبايل أو تحول أموالاً لصديق، ستظهر هنا.',
    emptyTxBtn: 'أضف رصيداً للبدء',
    walletTitle: 'محفظتي',
    demoWalletBadge: 'محفظة · جنيه مصري',
    pendingAmt: 'مبلغ قيد الانتظار',
    walletIdentifier: 'معرّف المحفظة',
    addMoneyTitle: 'إضافة رصيد للمحفظة',
    demoOnly: 'شحن بالبطاقة',
    chooseMethod: '١. اختر وسيلة شحن تجريبية',
    enterAmtEgp: '٢. أدخل المبلغ بالجنيه المصري',
    amtToAdd: 'المبلغ المراد إضافته',
    serviceFee: 'رسوم الخدمة',
    freeLabel: '0.00 ج.م (مجاناً)',
    totalAdded: 'الإجمالي المضاف للمحفظة',
    reviewAddBtn: 'مراجعة وإضافة الرصيد',
    addMoreBtn: 'إضافة رصيد آخر',
    recentWalletAct: 'أحدث حركات المحفظة',
    noWalletAct: 'لا توجد حركات شحن بعد',
    noWalletActSub: 'استخدم نموذج إضافة الرصيد أعلاه لتجربة شحن تجريبي.',
    confirmAddTitle: 'تأكيد إضافة الرصيد',
    confirmAddDesc: 'يرجى مراجعة تفاصيل الشحن التجريبي قبل التأكيد.',
    confirmAddBtn: 'تأكيد وإضافة',
    billsTitle: 'دفع الفواتير',
    searchBillersPlaceholder: 'ابحث عن جهة دفع (مثل كهرباء القاهرة، WE)...',
    billersNote: 'جميع الجهات المعروضة بيانات تجريبية وهمية',
    selectedBillerLbl: 'الجهة المختارة',
    meterAccountLbl: 'رقم العداد أو الحساب',
    checkBillBtn: 'استعلام عن الفاتورة التجريبية',
    billFound: 'تم العثور على الفاتورة',
    demoDataLbl: 'بيانات تجريبية',
    customerLbl: 'العميل',
    billPeriodLbl: 'فترة الفاتورة',
    amountDueLbl: 'المبلغ المستحق',
    totalToPayLbl: 'الإجمالي للدفع',
    confirmBillTitle: 'تأكيد دفع الفاتورة',
    confirmBillDesc: 'أنت على وشك دفع هذه الفاتورة التجريبية من محفظتك في سهل.',
    confirmPayBtn: 'تأكيد والدفع',
    viewTxBtn: 'عرض المعاملة',
    backDashBtn: 'العودة للرئيسية',
    transfersTitle: 'التحويلات',
    sendMoneyTitle: 'إرسال أموال لمستخدم سهل',
    availBalInline: 'الرصيد المتاح',
    recipientLbl: 'رقم موبايل المستلم أو معرّف سهل',
    amountEgpLbl: 'المبلغ (جنيه مصري)',
    noteOptionalLbl: 'ملاحظة (اختياري)',
    reviewTransferBtn: 'مراجعة التحويل',
    transferSummaryTitle: 'ملخص التحويل',
    recipientDemoLbl: 'المستلم',
    transferFeeLbl: 'رسوم التحويل',
    totalDeductedLbl: 'إجمالي المخصوم',
    transferInstantNote: 'راجع المبلغ قبل تأكيد التحويل.',
    confirmTransferTitle: 'تأكيد التحويل',
    confirmTransferDesc: 'يرجى تأكيد رغبتك في إرسال هذا التحويل التجريبي.',
    confirmSendBtn: 'تأكيد وإرسال',
    startAnotherTransfer: 'بدء تحويل جديد',
    transactionsTitle: 'سجل المعاملات',
    searchTxPlaceholder: 'ابحث بالاسم أو الجهة أو رقم المرجع...',
    allTypes: 'كل الأنواع',
    allStatuses: 'كل الحالات',
    dateCol: 'التاريخ',
    descCol: 'الوصف',
    typeCol: 'النوع',
    amountCol: 'المبلغ',
    statusCol: 'الحالة',
    txDetailsTitle: 'تفاصيل المعاملة',
    refNumber: 'رقم المرجع',
    dateTime: 'التاريخ والوقت',
    feeLbl: 'الرسوم',
    accountIdLbl: 'معرّف الحساب',
    statusTimeline: 'سجل الحالة',
    printableReceiptBtn: 'طباعة الإيصال',
    backToTxBtn: 'العودة للمعاملات',
    notificationsTitle: 'الإشعارات',
    notifSub: 'التنبيهات التجريبية وتحديثات النشاط.',
    markAllRead: 'تحديد الكل كمقروء',
    markRead: 'تحديد كمقروء',
    readLabel: 'مقروء',
    caughtUpTitle: 'أنت مطّلع على كل شيء',
    caughtUpSub: 'ستظهر تنبيهات الفواتير الجديدة وتحديثات التحويلات هنا.',
    helpTitle: 'المساعدة والدعم',
    searchFaqPlaceholder: 'ابحث في مواضيع المساعدة (مثل الفواتير، العربية، الرسوم)...',
    contactSupportTitle: 'التواصل مع الدعم',
    contactSupportSub: 'تصفّح مقالات المساعدة أو أرسل طلب دعم إلى سهل.',
    categoryLbl: 'التصنيف',
    subjectLbl: 'الموضوع',
    messageLbl: 'الرسالة',
    sendSupportBtn: 'إرسال رسالة',
    settingsTitle: 'الملف الشخصي والإعدادات',
    myProfile: 'ملفي الشخصي',
    editProfile: 'تعديل الملف',
    fullName: 'الاسم الكامل',
    mobileNumber: 'رقم الموبايل',
    emailAddress: 'البريد الإلكتروني',
    saveChanges: 'حفظ التغييرات',
    profSaved: 'تم تحديث بيانات الملف الشخصي بنجاح.',
    preferences: 'التفضيلات',
    langDirTitle: 'لغة التطبيق واتجاه العرض',
    langDirDesc: 'اختيار العربية يحوّل الواجهة بالكامل إلى الاتجاه من اليمين إلى اليسار (RTL).',
    securityTitle: 'الأمان',
    updatePassBtn: 'تحديث كلمة المرور',
    welcomeTitle: 'أهلاً بعودتك',
    welcomeSub: 'سجّل الدخول لإدارة محفظتك بالجنيه المصري، وإرسال الأموال، ودفع فواتيرك اليومية.',
    emailOrPhone: 'البريد الإلكتروني أو رقم الموبايل',
    password: 'كلمة المرور',
    rememberMe: 'تذكرني',
    signInBtn: 'تسجيل الدخول',
    noAccount: 'جديد على سهل؟',
    createAccountLink: 'إنشاء حساب جديد',
    sendResetBtn: 'إرسال تعليمات الاستعادة',
    backToSignIn: 'العودة لتسجيل الدخول',
    resetTitle: 'تعيين كلمة مرور جديدة',
    createTitle: 'إنشاء حساب',
    verifyTitle: 'تأكيد رقم الموبايل',
    footerNote: 'سهل — دفع الفواتير وتحويلات المحفظة بالجنيه المصري.',
  },
};

export interface LandingCopy {
  navHome: string;
  navFeatures: string;
  navHow: string;
  navAbout: string;
  navSupport: string;
  signIn: string;
  createAccount: string;
  openApp: string;
  menu: string;
  closeMenu: string;
  heroTitle: string;
  heroBody: string;
  getStarted: string;
  explore: string;
  heroNote: string;
  previewBalance: string;
  previewHint: string;
  valueTitle: string;
  valueBody: string;
  values: { title: string; body: string; icon: string }[];
  servicesTitle: string;
  servicesBody: string;
  servicesEmpty: string;
  servicesError: string;
  servicesLoading: string;
  howTitle: string;
  steps: { title: string; body: string }[];
  trustTitle: string;
  trustBody: string;
  trustItems: { title: string; body: string }[];
  aboutTitle: string;
  aboutBody: string;
  supportTitle: string;
  supportBody: string;
  supportAction: string;
  ctaTitle: string;
  ctaBody: string;
  footerBlurb: string;
  copyright: string;
}

export const LANDING_COPY: Record<Lang, LandingCopy> = {
  en: {
    navHome: 'Home',
    navFeatures: 'Features',
    navHow: 'How It Works',
    navAbout: 'About',
    navSupport: 'Support',
    signIn: 'Sign In',
    createAccount: 'Create Account',
    openApp: 'Open wallet',
    menu: 'Open menu',
    closeMenu: 'Close menu',
    heroTitle: 'The art of moving money',
    heroBody: 'One wallet for everyday bills and transfers, with the details in view before you confirm.',
    getStarted: 'Get Started',
    explore: 'Explore Features',
    heroNote: 'Egyptian pound wallet · bill inquiry · payment tracking',
    previewBalance: 'Available balance',
    previewHint: 'A preview of the Sahl wallet. Balances and payments come from your account after you sign in.',
    valueTitle: 'Built for everyday payments',
    valueBody: 'Sahl keeps the steps short: fund a wallet, choose a service, and follow the payment.',
    values: [
      { icon: 'receipt_long', title: 'Simple bill payments', body: 'Look up a bill and pay it from your wallet when the service is available.' },
      { icon: 'account_balance_wallet', title: 'Wallet management', body: 'See your available balance, held amount, and add funds to the wallet.' },
      { icon: 'monitoring', title: 'Clear payment tracking', body: 'Each payment keeps a reference, status, and history you can open later.' },
      { icon: 'payments', title: 'Wallet transfers', body: 'Send money to another Sahl customer using their contact identifier.' },
      { icon: 'request_quote', title: 'Fees shown before you pay', body: 'A quote shows the principal, service fee, and total before you confirm.' },
    ],
    servicesTitle: 'Services in the catalog',
    servicesBody: 'These are the active biller categories returned by Sahl. A category appears here only when the catalog includes it.',
    servicesEmpty: 'No active billers are published yet. They will show here when the catalog has services.',
    servicesError: 'The service catalog could not be loaded. You can still create an account and try again from Pay Bills.',
    servicesLoading: 'Loading services…',
    howTitle: 'How it works',
    steps: [
      { title: 'Create your account', body: 'Register with your name, email or mobile number, and a password.' },
      { title: 'Add funds to your wallet', body: 'Top up the wallet from the wallet screen. The balance updates from the ledger.' },
      { title: 'Choose a service', body: 'Pick a biller, enter the account details it asks for, and review the quote.' },
      { title: 'Confirm and track', body: 'Pay from your wallet, then follow the status in your payment history.' },
    ],
    trustTitle: 'What you can rely on',
    trustBody: 'Sahl shows the account, wallet, and payment information the application actually stores.',
    trustItems: [
      { title: 'Signed-in account access', body: 'Wallet and payment screens stay behind sign-in. A failed session returns you to Sign In.' },
      { title: 'Wallet balance', body: 'Available and held balances come from your wallet, not from sample figures.' },
      { title: 'Payment status', body: 'Completed, pending, and failed payments keep their status and reference.' },
      { title: 'Transaction list', body: 'Wallet activity is listed from your ledger so you can review what moved.' },
    ],
    aboutTitle: 'About Sahl',
    aboutBody: 'Sahl is a bill-payment and wallet application for everyday Egyptian pound payments. The public site introduces the product. Your wallet, billers, and history live in the signed-in application.',
    supportTitle: 'Support',
    supportBody: 'Help topics and the support form are available after you sign in, on the Help & Support page. There is no separate public contact desk in this application.',
    supportAction: 'Sign in for support',
    ctaTitle: 'Make every payment simpler.',
    ctaBody: 'Everything you need to manage your everyday payments, in one place.',
    footerBlurb: 'Pay bills, hold a wallet balance, and review your payments.',
    copyright: 'Sahl',
  },
  ar: {
    navHome: 'الرئيسية',
    navFeatures: 'المزايا',
    navHow: 'كيف يعمل',
    navAbout: 'عن سهل',
    navSupport: 'الدعم',
    signIn: 'تسجيل الدخول',
    createAccount: 'إنشاء حساب',
    openApp: 'فتح المحفظة',
    menu: 'فتح القائمة',
    closeMenu: 'إغلاق القائمة',
    heroTitle: 'أموالك.\nبآفاق أوسع.',
    heroBody: 'محفظة واحدة لفواتيرك وتحويلاتك اليومية، مع وضوح التفاصيل قبل التأكيد.',
    getStarted: 'ابدأ الآن',
    explore: 'استكشف المزايا',
    heroNote: 'محفظة بالجنيه المصري · استعلام عن الفاتورة · متابعة الدفع',
    previewBalance: 'الرصيد المتاح',
    previewHint: 'معاينة لشكل محفظة سهل. الرصيد والمدفوعات تظهر من حسابك بعد تسجيل الدخول.',
    valueTitle: 'مصمم للمدفوعات اليومية',
    valueBody: 'الخطوات قصيرة: أضف رصيداً، اختر خدمة، ثم تابع حالة الدفع.',
    values: [
      { icon: 'receipt_long', title: 'دفع فواتير بسيط', body: 'استعلم عن الفاتورة وادفعها من محفظتك عندما تكون الخدمة متاحة.' },
      { icon: 'account_balance_wallet', title: 'إدارة المحفظة', body: 'اطلع على الرصيد المتاح والمبلغ المحجوز وأضف أموالاً إلى المحفظة.' },
      { icon: 'monitoring', title: 'متابعة واضحة للدفع', body: 'كل عملية تحتفظ برقم مرجع وحالة وسجل يمكنك فتحه لاحقاً.' },
      { icon: 'payments', title: 'تحويلات المحفظة', body: 'أرسل أموالاً إلى عميل آخر باستخدام معرّف التواصل الخاص به.' },
      { icon: 'request_quote', title: 'الرسوم قبل التأكيد', body: 'يعرض عرض السعر أصل المبلغ ورسوم الخدمة والإجمالي قبل أن تؤكد.' },
    ],
    servicesTitle: 'الخدمات في الدليل',
    servicesBody: 'هذه فئات جهات الدفع النشطة التي يعيدها التطبيق. لا تظهر فئة إلا إذا كانت موجودة في الدليل.',
    servicesEmpty: 'لا توجد جهات دفع نشطة بعد. ستظهر هنا عندما يضم الدليل خدمات.',
    servicesError: 'تعذر تحميل دليل الخدمات. يمكنك إنشاء حساب ثم المحاولة من صفحة دفع الفواتير.',
    servicesLoading: 'جارٍ تحميل الخدمات…',
    howTitle: 'كيف يعمل',
    steps: [
      { title: 'أنشئ حسابك', body: 'سجّل باسمك وبريدك أو رقم موبايلك وكلمة مرور.' },
      { title: 'أضف رصيداً للمحفظة', body: 'اشحن المحفظة من شاشة المحفظة. يتحدّث الرصيد من سجل الحركات.' },
      { title: 'اختر خدمة', body: 'حدد جهة الدفع، وأدخل البيانات المطلوبة، ثم راجع عرض السعر.' },
      { title: 'أكّد وتابع', body: 'ادفع من محفظتك، ثم تابع الحالة في سجل المدفوعات.' },
    ],
    trustTitle: 'ما يمكنك الاعتماد عليه',
    trustBody: 'يعرض سهل بيانات الحساب والمحفظة والمدفوعات التي يحفظها التطبيق فعلاً.',
    trustItems: [
      { title: 'دخول بحساب', body: 'شاشات المحفظة والدفع محمية بتسجيل الدخول. الجلسة غير الصالحة تعيدك إلى صفحة الدخول.' },
      { title: 'رصيد المحفظة', body: 'الرصيد المتاح والمحجوز يأتيان من محفظتك، وليس من أرقام تجريبية.' },
      { title: 'حالة الدفع', body: 'تحتفظ العمليات المكتملة والمعلّقة والفاشلة بحالتها ورقمها المرجعي.' },
      { title: 'سجل الحركات', body: 'تظهر حركة المحفظة من السجل حتى تراجع ما تم خصمه أو إضافته.' },
    ],
    aboutTitle: 'عن سهل',
    aboutBody: 'سهل تطبيق لدفع الفواتير وإدارة محفظة بالجنيه المصري. الصفحة العامة تعرّف بالمنتج. المحفظة وجهات الدفع والسجل موجودة داخل التطبيق بعد تسجيل الدخول.',
    supportTitle: 'الدعم',
    supportBody: 'مواضيع المساعدة ونموذج الدعم متاحان بعد تسجيل الدخول في صفحة المساعدة والدعم. لا يوجد مكتب تواصل عام منفصل في هذا التطبيق.',
    supportAction: 'ادخل للوصول إلى الدعم',
    ctaTitle: 'اجعل كل دفعة أبسط.',
    ctaBody: 'كل ما تحتاجه لإدارة مدفوعاتك اليومية، في مكان واحد.',
    footerBlurb: 'ادفع الفواتير، واحتفظ برصيد المحفظة، وراجع مدفوعاتك.',
    copyright: 'سهل',
  },
};
