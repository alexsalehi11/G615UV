#include <Protocol/PartitionInfo.h>

/* Restrict cross-volume boot to a USB origin and one NVMe GPT ESP.
 * Never select a volume by enumeration order. */
enum transport { INVALID_PATH, LOCAL, USB_MEDIA, NVME_MEDIA };
static enum transport transport_of(EFI_BOOT_SERVICES *bs, EFI_HANDLE dev) {
    UINT8 *p = NULL;
    if (EFI_ERROR(bs->HandleProtocol(dev, &pathid, (VOID **)&p)) || !p)
        return INVALID_PATH;
    int usb = 0, nvme = 0;
    for (UINTN i = 0; i <= 4092;) {
        UINTN n = p[i+2] | ((UINTN)p[i+3] << 8);
        if (n < 4 || n > 4096-i) return INVALID_PATH;
        if (p[i] == END_DEVICE_PATH_TYPE) {
            if (!i || n != 4 || p[i+1] != END_ENTIRE_DEVICE_PATH_SUBTYPE)
                return INVALID_PATH;
            return usb ? USB_MEDIA : nvme ? NVME_MEDIA : LOCAL;
        }
        if (p[i] == MESSAGING_DEVICE_PATH) {
            switch (p[i+1]) {
            case MSG_USB_DP: case MSG_USB_CLASS_DP: case MSG_USB_WWID_DP:
                usb = 1; break;
            case MSG_NVME_NAMESPACE_DP:
                nvme = n == 16; break;
            }
        }
        i += n;
    }
    return INVALID_PATH;
}
static EFI_HANDLE destination(EFI_BOOT_SERVICES *bs, EFI_HANDLE origin) {
    enum transport t = transport_of(bs, origin);
    if (t == INVALID_PATH) return NULL;
    if (t != USB_MEDIA) return origin;
    EFI_GUID info = EFI_PARTITION_INFO_PROTOCOL_GUID;
    EFI_HANDLE *list = NULL, found = NULL;
    UINTN count = 0;
    if (!bs->LocateHandleBuffer ||
        EFI_ERROR(bs->LocateHandleBuffer(ByProtocol,&fsid,NULL,&count,&list)) || !list)
        return NULL;
    for (UINTN i=0; i<count; ++i) {
        EFI_PARTITION_INFO_PROTOCOL *part = NULL;
        if (list[i] == origin || transport_of(bs,list[i]) != NVME_MEDIA) continue;
        if (EFI_ERROR(bs->HandleProtocol(list[i],&info,(VOID **)&part)) || !part ||
            part->Revision < EFI_PARTITION_INFO_PROTOCOL_REVISION ||
            part->Type != PARTITION_TYPE_GPT || part->System != 1) continue;
        if (found) { found = NULL; break; }
        found = list[i];
    }
    bs->FreePool(list);
    return found;
}
