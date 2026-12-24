/* G615UV 4. Automatic per-boot profile for G615JPR.321 only.
 * No setup or boot entry changes. No key enrollment. Windows is loaded
 * using the normal UEFI LoadImage path and its firmware security policy.
 */
#include <Uefi.h>
#include <Protocol/LoadedImage.h>
#include <Protocol/DevicePath.h>
#include <Protocol/SimpleFileSystem.h>
#include "apply.h"
#include "bootlog.h"
#include "bootui.h"

static EFI_GUID loaded=EFI_LOADED_IMAGE_PROTOCOL_GUID;
static EFI_GUID fsid=EFI_SIMPLE_FILE_SYSTEM_PROTOCOL_GUID;
static EFI_GUID pathid=EFI_DEVICE_PATH_PROTOCOL_GUID;
#include "destination.h"
static CHAR16 bootfile[]=L"\\EFI\\Microsoft\\Boot\\bootmgfw.efi";
static CHAR16 cfgfile[]=L"\\EFI\\G615UV\\uv.cfg";
static UINT8 bytes[MAX_CFG+1];
static UINTN config_length;
static Profile profile;
static void say(EFI_SYSTEM_TABLE *st,CHAR16 *msg){
    if(st->ConOut && st->ConOut->OutputString)st->ConOut->OutputString(st->ConOut,msg);
}
static EFI_FILE_PROTOCOL *open_volume(EFI_BOOT_SERVICES *bs,EFI_HANDLE dev){
    EFI_SIMPLE_FILE_SYSTEM_PROTOCOL *fs=NULL;
    EFI_FILE_PROTOCOL *root=NULL;
    if(EFI_ERROR(bs->HandleProtocol(dev,&fsid,(VOID**)&fs)) || !fs ||
       EFI_ERROR(fs->OpenVolume(fs,&root)))return NULL;
    return root;
}
static EFI_STATUS config(EFI_FILE_PROTOCOL *root){
    EFI_FILE_PROTOCOL *file=NULL;
    if(!root)return EFI_NOT_FOUND;
    EFI_STATUS s=root->Open(root,&file,cfgfile,EFI_FILE_MODE_READ,0);
    if(EFI_ERROR(s)||!file)return EFI_ERROR(s)?s:EFI_NOT_FOUND;
    UINTN nread=0;
    while(nread<sizeof(bytes)){
        UINTN n=sizeof(bytes)-nread;
        s=file->Read(file,&n,bytes+nread);
        if(EFI_ERROR(s)||!n)break;
        if(n>sizeof(bytes)-nread){s=EFI_BAD_BUFFER_SIZE;break;}
        nread+=n;
    }
    file->Close(file);
    if(EFI_ERROR(s))return s;
    if(!parse_cfg(bytes,(unsigned)nread,&profile))return EFI_INVALID_PARAMETER;
    config_length=nread;
    return EFI_SUCCESS;
}
/* Equivalent to FileDevicePath(DeviceHandle, bootfile). Retain *all*
 * hardware and partition nodes. Reject a malformed or multi-instance path.
 * No fallback to the removable media loader. */
static EFI_STATUS windows(EFI_BOOT_SERVICES *bs,EFI_HANDLE image,EFI_HANDLE dev,EFI_HANDLE *child){
    EFI_DEVICE_PATH_PROTOCOL *path=NULL;
    EFI_STATUS s=bs->HandleProtocol(dev,&pathid,(VOID**)&path);
    if(EFI_ERROR(s)||!path)return EFI_NOT_FOUND;
    UINT8 *src=(UINT8*)path;
    UINTN len=0;
    while(len<=4092){
        UINTN size=src[len+2]|((UINTN)src[len+3]<<8);
        if(size<4 || size>4096-len)return EFI_LOAD_ERROR;
        if(src[len]==END_DEVICE_PATH_TYPE){
            if(size!=4 || src[len+1]!=END_ENTIRE_DEVICE_PATH_SUBTYPE)return EFI_LOAD_ERROR;
            break;
        }
        len+=size;
    }
    if(!len || len>4092)return EFI_LOAD_ERROR;
    const UINTN n=4+sizeof(bootfile);
    UINT8 *p=NULL;
    s=bs->AllocatePool(EfiBootServicesData,len+n+4,(VOID**)&p);
    if(EFI_ERROR(s)||!p)return EFI_OUT_OF_RESOURCES;
    bs->CopyMem(p,src,len);
    p[len]=MEDIA_DEVICE_PATH;p[len+1]=MEDIA_FILEPATH_DP;
    p[len+2]=(UINT8)n;p[len+3]=(UINT8)(n>>8);
    bs->CopyMem(p+len+4,bootfile,sizeof(bootfile));
    bs->CopyMem(p+len+n,src+len,4);
    *child=NULL;
    s=bs->LoadImage(FALSE,image,(EFI_DEVICE_PATH_PROTOCOL*)p,NULL,0,child);
    bs->FreePool(p);
    if(EFI_ERROR(s)||!*child||*child==image){
        if(*child&&*child!=image)bs->UnloadImage(*child);
        *child=NULL;
        return EFI_ERROR(s)?s:EFI_LOAD_ERROR;
    }
    return EFI_SUCCESS;
}
EFI_STATUS EFIAPI EfiMain(EFI_HANDLE image,EFI_SYSTEM_TABLE *st){
    if(!image||!st||!st->BootServices)return EFI_INVALID_PARAMETER;
    EFI_BOOT_SERVICES *bs=st->BootServices;
    EFI_LOADED_IMAGE_PROTOCOL *li=NULL;
    EFI_HANDLE child=NULL;
    EFI_STATUS s=bs->HandleProtocol(image,&loaded,(VOID**)&li);
    if(EFI_ERROR(s)||!li||!li->DeviceHandle)return EFI_NOT_FOUND;
    EFI_HANDLE dev=li->DeviceHandle;
    EFI_FILE_PROTOCOL *root=open_volume(bs,dev);
    EFI_STATUS cfg=config(root);
    EFI_HANDLE target=destination(bs,dev);
    s=target ? windows(bs,image,target,&child) : EFI_NOT_FOUND;
    if(EFI_ERROR(s)){
        say(st,L"G615UV - Windows loader unavailable, no changes\r\n");
        write_log(root,"Windows loader failed before tuning",NULL,s);
        if(root)root->Close(root);
        return s;
    }
    ui_start(st,root,&profile,bytes,config_length);
    if(!EFI_ERROR(cfg)){
        write_log(root,"Started, Windows loader ready, awaiting profile result",NULL,0);
        apply_profile(st,&profile);
    }else run.failure="Invalid or unavailable uv.cfg";
    const char *state;
    int uncertain=0;
    if(!run.failure){
        state="Verified 14/14 - starting Windows";
    }else if(!run.dirty && !run.scope_asked){
        state="Skipped - starting Windows";
    }else if(run.restored){
        state="Not applied, prior settings restored - starting Windows";
    }else{
        state="Rollback unconfirmed - returning to firmware";
        uncertain=1;
    }
    int logged=write_log(root,state,&profile,cfg);
    if(root)root->Close(root);
    ui_end(logged,state);
    if(uncertain){
        bs->UnloadImage(child);
        return EFI_DEVICE_ERROR;
    }
    s=bs->StartImage(child,NULL,NULL);
    /* A successful OS handoff does not return to this app. */
    if(!run.failure)fail_run("Windows Boot Manager returned");
    root=open_volume(bs,dev);
    write_log(root,run.restored||(!run.dirty&&!run.scope_asked)?
              "Windows returned - prior settings retained or restored":
              "Windows returned - rollback unconfirmed",&profile,s);
    if(root)root->Close(root);
    say(st,L"G615UV - Windows Boot Manager returned\r\n");
    return s;
}
